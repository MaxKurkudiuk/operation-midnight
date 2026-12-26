using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using OperationMidnight.Api.Models;
using OperationMidnight.Api.Puzzles;
using OperationMidnight.Api.Services;

namespace OperationMidnight.Api.Hubs;

/// <summary>Єдиний SignalR-хай гри «Операція: Північ» (/hubs/game).</summary>
/// <remarks>
/// Залежності: <see cref="IRoomManager"/>, колекція <see cref="IPuzzleHandler"/>,
/// <see cref="IHostEnvironment"/> (dev-методи). <c>IOptions&lt;GameOptions&gt;</c>
/// хабові не потрібен: опції читають <see cref="RoomManager"/> та хендлери кімнат.
/// Тексти та ефекти dev-методів — за ActionContract.md §2 («Dev-методи»).
/// </remarks>
public class GameHub(
    IRoomManager manager,
    IEnumerable<IPuzzleHandler> puzzleHandlers,
    IHostEnvironment environment) : Hub
{
    private const string StateUpdatedEvent = "StateUpdated";
    private const string ActionFeedbackEvent = "ActionFeedback";

    public async Task<JoinResultDto> CreateRoom(string playerName)
    {
        var result = manager.CreateRoom(playerName, Context.ConnectionId);

        if (result.Success && result.RoomCode is string roomCode)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, roomCode);
        }

        return result;
    }

    public async Task<JoinResultDto> JoinRoom(string roomCode, string playerName)
    {
        var result = manager.JoinRoom(roomCode, playerName, Context.ConnectionId);

        if (result.Success && result.RoomCode is string joinedRoomCode)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, joinedRoomCode);
            await BroadcastStateAsync(joinedRoomCode, result.State);
        }

        return result;
    }

    public async Task<JoinResultDto> Reconnect(string roomCode, string playerToken)
    {
        var result = manager.Reconnect(roomCode, playerToken, Context.ConnectionId);

        if (result.Success && result.RoomCode is string joinedRoomCode)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, joinedRoomCode);
            await BroadcastStateAsync(joinedRoomCode, result.State);
        }

        return result;
    }

    public async Task<ActionFeedbackDto> PerformAction(
        string roomCode,
        string playerToken,
        string actionType,
        JsonElement payload)
    {
        if (!manager.TryGetRoom(roomCode, out var room))
        {
            return Fail("Кімнату не знайдено.");
        }

        var role = manager.FindRoleByToken(room, playerToken);
        if (role == PlayerRole.None)
        {
            return Fail("Сесію не знайдено. Оновіть сторінку.");
        }

        RoomStateDto? snapshot = null;
        ActionFeedbackDto? partnerFeedback = null;
        ActionFeedbackDto callerFeedback;

        lock (room.SyncLock)
        {
            if (room.Status == GameStatus.WaitingForPlayers)
            {
                callerFeedback = Fail("Очікуємо приєднання другого гравця.");
            }
            else if (room.Status != GameStatus.InProgress)
            {
                callerFeedback = Fail("Гра вже завершена.");
            }
            else
            {
                // Перевірка actionType (контракт §1.2): невідома ніде →
                // «Невідома дія.»; відома, але іншої кімнати → «Ця дія зараз
                // недоступна.»; payload валідує сам хендлер (§5).
                if (!ActionTypes.IsKnown(actionType))
                {
                    callerFeedback = Fail("Невідома дія.");
                }
                else if (!ActionTypes.IsActionOfRoom(room.CurrentRoomIndex, actionType))
                {
                    callerFeedback = Fail("Ця дія зараз недоступна.");
                }
                else
                {
                    // Хендлер обирається за RoomIndex == CurrentRoomIndex; якщо для
                    // кімнати хендлера ще немає — «Невідома дія.».
                    var handler = puzzleHandlers.FirstOrDefault(h => h.RoomIndex == room.CurrentRoomIndex);

                    if (handler is null)
                    {
                        callerFeedback = Fail("Невідома дія.");
                    }
                    else
                    {
                        var result = handler.Handle(room, role, actionType, payload);
                        callerFeedback = result.Caller;
                        partnerFeedback = result.Partner;
                    }
                }

                snapshot = RoomStateProjector.ToDto(room, DateTime.UtcNow);
            }
        }

        if (snapshot is not null)
        {
            await Clients.Group(room.RoomCode).SendAsync(StateUpdatedEvent, snapshot);
        }

        if (partnerFeedback is not null)
        {
            await Clients
                .GroupExcept(room.RoomCode, Context.ConnectionId)
                .SendAsync(ActionFeedbackEvent, partnerFeedback);
        }

        return callerFeedback;
    }

    public async Task<ActionFeedbackDto> DevSetRoom(string roomCode, string playerToken, int roomIndex)
    {
        if (!environment.IsDevelopment())
        {
            return Fail("Невідома дія.");
        }

        if (!manager.TryGetRoom(roomCode, out var room))
        {
            return Fail("Кімнату не знайдено.");
        }

        if (manager.FindRoleByToken(room, playerToken) == PlayerRole.None)
        {
            return Fail("Сесію не знайдено. Оновіть сторінку.");
        }

        RoomStateDto? snapshot = null;
        ActionFeedbackDto feedback;

        lock (room.SyncLock)
        {
            if (roomIndex is < 1 or > 3)
            {
                feedback = Fail("Некоректні дані дії.");
            }
            else
            {
                room.CurrentRoomIndex = roomIndex;
                feedback = new ActionFeedbackDto(true, $"Кімнату переключено на {roomIndex}.");
                snapshot = RoomStateProjector.ToDto(room, DateTime.UtcNow);
            }
        }

        if (snapshot is not null)
        {
            await Clients.Group(room.RoomCode).SendAsync(StateUpdatedEvent, snapshot);
        }

        return feedback;
    }

    public async Task<ActionFeedbackDto> DevSetRemaining(string roomCode, string playerToken, int seconds)
    {
        if (!environment.IsDevelopment())
        {
            return Fail("Невідома дія.");
        }

        if (!manager.TryGetRoom(roomCode, out var room))
        {
            return Fail("Кімнату не знайдено.");
        }

        if (manager.FindRoleByToken(room, playerToken) == PlayerRole.None)
        {
            return Fail("Сесію не знайдено. Оновіть сторінку.");
        }

        RoomStateDto? snapshot = null;
        ActionFeedbackDto feedback;

        lock (room.SyncLock)
        {
            if (room.Status == GameStatus.WaitingForPlayers)
            {
                feedback = Fail("Очікуємо приєднання другого гравця.");
            }
            else if (room.Status != GameStatus.InProgress)
            {
                feedback = Fail("Гра вже завершена.");
            }
            else if (seconds < 0 || seconds > room.RoundMinutes * 60)
            {
                feedback = Fail("Некоректні дані дії.");
            }
            else
            {
                room.EndsAtUtc = DateTime.UtcNow.AddSeconds(seconds);
                feedback = new ActionFeedbackDto(true, $"Залишок часу встановлено: {seconds} с.");
                snapshot = RoomStateProjector.ToDto(room, DateTime.UtcNow);
            }
        }

        if (snapshot is not null)
        {
            await Clients.Group(room.RoomCode).SendAsync(StateUpdatedEvent, snapshot);
        }

        return feedback;
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var room = manager.HandleDisconnect(Context.ConnectionId);

        if (room is not null)
        {
            RoomStateDto snapshot;
            lock (room.SyncLock)
            {
                snapshot = RoomStateProjector.ToDto(room, DateTime.UtcNow);
            }

            await Clients.Group(room.RoomCode).SendAsync(StateUpdatedEvent, snapshot);
        }

        await base.OnDisconnectedAsync(exception);
    }

    private Task BroadcastStateAsync(string roomCode, RoomStateDto? state) =>
        state is null ? Task.CompletedTask : Clients.Group(roomCode).SendAsync(StateUpdatedEvent, state);

    private static ActionFeedbackDto Fail(string message) => new(false, message);
}
