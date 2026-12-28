using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using OperationMidnight.Api.Models;
using OperationMidnight.Api.Puzzles;

namespace OperationMidnight.Api.Services;

/// <summary>In-memory менеджер кімнат. Усі зміни стану — під <c>lock (room.SyncLock)</c>.</summary>
public class RoomManager(IOptions<GameOptions> options) : IRoomManager
{
    /// <summary>Алфавіт кодів кімнат: латинські літери без I та O.</summary>
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ";

    private const string NameError = "Введіть ім'я (від 2 до 20 символів).";
    private const string CodeError = "Код кімнати — 4 латинські літери.";
    private const string RoomNotFoundError = "Кімнату не знайдено.";
    private const string SessionNotFoundError = "Сесію не знайдено.";

    private readonly ConcurrentDictionary<string, GameRoom> _rooms = new(StringComparer.Ordinal);
    private readonly GameOptions _options = options.Value;

    public JoinResultDto CreateRoom(string playerName, string connectionId)
    {
        if (!TryNormalizeName(playerName, out var name))
        {
            return Fail(NameError);
        }

        var now = DateTime.UtcNow;
        var player = new PlayerInfo
        {
            Name = name,
            Token = Guid.NewGuid().ToString("N"),
            ConnectionId = connectionId,
            IsConnected = true,
        };

        while (true)
        {
            var room = new GameRoom
            {
                RoomCode = GenerateRoomCode(),
                CreatedAtUtc = now,
                RoundMinutes = _options.RoundMinutes,
                Player1 = player,
                // Випадкові на кожну гру значення (§6): еталон гірлянди й ціль
                // радіо, код гаража, варіант «зеленої зони» і код маршруту.
                Room1 = GameRules.CreateRoom1State(),
                Room2 = GameRules.CreateRoom2State(),
                Room3 = GameRules.CreateRoom3State(),
            };

            if (_rooms.TryAdd(room.RoomCode, room))
            {
                lock (room.SyncLock)
                {
                    return Success(room, player, PlayerRole.Player1, RoomStateProjector.ToDto(room, now));
                }
            }
        }
    }

    public JoinResultDto JoinRoom(string roomCode, string playerName, string connectionId)
    {
        if (!TryNormalizeName(playerName, out var name))
        {
            return Fail(NameError);
        }

        if (!TryNormalizeCode(roomCode, out var code))
        {
            return Fail(CodeError);
        }

        if (!_rooms.TryGetValue(code, out var room))
        {
            return Fail(RoomNotFoundError);
        }

        lock (room.SyncLock)
        {
            if (room.Player2 is not null)
            {
                return Fail("Кімната вже заповнена.");
            }

            if (room.Status != GameStatus.WaitingForPlayers)
            {
                return Fail("Гра в цій кімнаті вже почалася.");
            }

            var now = DateTime.UtcNow;
            var player = new PlayerInfo
            {
                Name = name,
                Token = Guid.NewGuid().ToString("N"),
                ConnectionId = connectionId,
                IsConnected = true,
            };

            room.Player2 = player;
            room.Status = GameStatus.InProgress;
            room.StartedAtUtc = now;
            room.EndsAtUtc = now.AddMinutes(room.RoundMinutes);

            return Success(room, player, PlayerRole.Player2, RoomStateProjector.ToDto(room, now));
        }
    }

    public JoinResultDto Reconnect(string roomCode, string playerToken, string newConnectionId)
    {
        if (!TryNormalizeCode(roomCode, out var code))
        {
            return Fail(CodeError);
        }

        if (!_rooms.TryGetValue(code, out var room))
        {
            return Fail(RoomNotFoundError);
        }

        lock (room.SyncLock)
        {
            var role = FindRoleLocked(room, playerToken);
            if (role == PlayerRole.None)
            {
                return Fail(SessionNotFoundError);
            }

            var player = role == PlayerRole.Player1 ? room.Player1 : room.Player2;
            player!.ConnectionId = newConnectionId;
            player.IsConnected = true;

            return Success(room, player, role, RoomStateProjector.ToDto(room, DateTime.UtcNow));
        }
    }

    public bool TryGetRoom(string roomCode, out GameRoom room)
    {
        room = null!;

        if (!TryNormalizeCode(roomCode, out var code))
        {
            return false;
        }

        if (_rooms.TryGetValue(code, out var found))
        {
            room = found;
            return true;
        }

        return false;
    }

    public PlayerRole FindRoleByToken(GameRoom room, string playerToken)
    {
        lock (room.SyncLock)
        {
            return FindRoleLocked(room, playerToken);
        }
    }

    public GameRoom? HandleDisconnect(string connectionId)
    {
        foreach (var room in _rooms.Values)
        {
            lock (room.SyncLock)
            {
                // Гравець стає офлайн, лише якщо це його чинне з'єднання
                // (старий ConnectionId після Reconnect ігнорується).
                if (room.Player1?.ConnectionId == connectionId)
                {
                    room.Player1.IsConnected = false;
                    return room;
                }

                if (room.Player2?.ConnectionId == connectionId)
                {
                    room.Player2.IsConnected = false;
                    return room;
                }
            }
        }

        return null;
    }

    public IReadOnlyCollection<GameRoom> GetActiveRooms() => _rooms.Values.ToArray();

    public void RemoveExpiredRooms()
    {
        var now = DateTime.UtcNow;
        var ttl = TimeSpan.FromHours(_options.RoomTtlHours);

        foreach (var (code, room) in _rooms)
        {
            if (now - room.CreatedAtUtc > ttl)
            {
                _rooms.TryRemove(code, out _);
            }
        }
    }

    private static string GenerateRoomCode()
    {
        var code = new char[4];
        for (var i = 0; i < code.Length; i++)
        {
            code[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
        }

        return new string(code);
    }

    private static PlayerRole FindRoleLocked(GameRoom room, string playerToken)
    {
        if (room.Player1?.Token == playerToken)
        {
            return PlayerRole.Player1;
        }

        if (room.Player2?.Token == playerToken)
        {
            return PlayerRole.Player2;
        }

        return PlayerRole.None;
    }

    private static bool TryNormalizeName(string playerName, out string name)
    {
        name = playerName?.Trim() ?? string.Empty;
        return name.Length is >= 2 and <= 20;
    }

    private static bool TryNormalizeCode(string? roomCode, out string code)
    {
        code = roomCode?.Trim().ToUpperInvariant() ?? string.Empty;
        return code.Length == 4 && code.All(c => c is >= 'A' and <= 'Z');
    }

    private static JoinResultDto Fail(string error) => new() { Success = false, Error = error };

    private static JoinResultDto Success(GameRoom room, PlayerInfo player, PlayerRole role, RoomStateDto state) =>
        new()
        {
            Success = true,
            RoomCode = room.RoomCode,
            PlayerToken = player.Token,
            Role = role,
            State = state,
        };
}
