using Microsoft.Extensions.Options;
using OperationMidnight.Api.Models;
using OperationMidnight.Api.Puzzles;
using OperationMidnight.Api.Services;

namespace OperationMidnight.Api.Tests;

public class RoomManagerTests
{
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string NameError = "Введіть ім'я (від 2 до 20 символів).";
    private const string CodeError = "Код кімнати — 4 латинські літери.";

    private static RoomManager CreateManager() =>
        new(Options.Create(new GameOptions { RoundMinutes = 30, RoomTtlHours = 2 }));

    [Fact]
    public void CreateRoom_GeneratesUniqueCodesFromAlphabet()
    {
        var manager = CreateManager();
        var codes = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < 50; i++)
        {
            var result = manager.CreateRoom($"Гравець {i}", $"conn-{i}");

            Assert.True(result.Success);
            Assert.Null(result.Error);
            Assert.NotNull(result.RoomCode);
            Assert.Equal(4, result.RoomCode!.Length);
            Assert.True(result.RoomCode.All(c => CodeAlphabet.Contains(c)));
            Assert.True(codes.Add(result.RoomCode), "Код кімнати має бути унікальним.");
            Assert.NotNull(result.PlayerToken);
            Assert.Equal(PlayerRole.Player1, result.Role);
            Assert.NotNull(result.State);
            Assert.Equal(GameStatus.WaitingForPlayers, result.State!.Status);
        }
    }

    [Fact]
    public void CreateRoom_RegistersPlayer1AsConnected()
    {
        var manager = CreateManager();

        var result = manager.CreateRoom("Створювач", "c1");

        Assert.True(result.Success);
        Assert.True(manager.TryGetRoom(result.RoomCode!, out var room));
        Assert.Equal("Створювач", room.Player1!.Name);
        Assert.Equal("c1", room.Player1.ConnectionId);
        Assert.True(room.Player1.IsConnected);
        Assert.Null(room.Player2);
        Assert.Equal(GameStatus.WaitingForPlayers, room.Status);
        Assert.Equal(1, room.CurrentRoomIndex);
    }

    [Fact]
    public void CreateRoom_InitializesRoom2DataFromGameRules()
    {
        var manager = CreateManager();

        var result = manager.CreateRoom("Створювач", "c1");

        Assert.True(manager.TryGetRoom(result.RoomCode!, out var room));
        Assert.Equal(3, room.Room2.GiftOrders.Count);
        Assert.Equal(8, room.Room2.LetterArchive.Count);
        Assert.Equal(GameRules.GiftOrders, room.Room2.GiftOrders);
        Assert.Equal(GameRules.LetterArchive, room.Room2.LetterArchive);
    }

    [Fact]
    public void CreateRoom_Room2ListsArePerRoomCopies()
    {
        var manager = CreateManager();
        var first = manager.CreateRoom("Створювач", "c1");
        var second = manager.CreateRoom("Другий", "c2");

        Assert.True(manager.TryGetRoom(first.RoomCode!, out var room1));
        Assert.True(manager.TryGetRoom(second.RoomCode!, out var room2));

        Assert.NotSame(room1.Room2.GiftOrders, room2.Room2.GiftOrders);
        Assert.NotSame(room1.Room2.LetterArchive, room2.Room2.LetterArchive);

        room1.Room2.GiftOrders.Add(new GiftOrder("Хтось", 1.0, "Red", "Star"));
        room1.Room2.LetterArchive.Add(new LetterEntry("Хтось", "Red", "Star"));

        Assert.Equal(3, room2.Room2.GiftOrders.Count);
        Assert.Equal(8, room2.Room2.LetterArchive.Count);
        Assert.Equal(3, GameRules.GiftOrders.Count);
        Assert.Equal(8, GameRules.LetterArchive.Count);
    }

    [Fact]
    public void CreateRoom_InitializesRandomizedPerGameValues()
    {
        // §6: на створення кімната отримує випадкові еталон гірлянди й ціль
        // радіо, код гаража, варіант «зеленої зони» і код маршруту.
        var manager = CreateManager();

        var result = manager.CreateRoom("Створювач", "c1");

        Assert.True(manager.TryGetRoom(result.RoomCode!, out var room));
        Assert.Equal(GameRules.GarlandLength, room.Room1.GarlandReference.Count);
        Assert.All(room.Room1.GarlandReference, color => Assert.Contains(color, GameRules.GarlandColors));
        Assert.InRange(room.Room1.RadioTargetFrequency!.Value, 88.5, 100.0);
        Assert.Matches("^[0-9]{2}:[0-9]{2}$", room.Room1.ClockTarget!);
        var clockParts = room.Room1.ClockTarget!.Split(':');
        Assert.InRange(int.Parse(clockParts[0]), 0, 23);
        Assert.Contains(int.Parse(clockParts[1]), new[] { 0, 15, 30, 45 });
        Assert.Matches("^[0-9]{4}$", room.Room2.GarageCode ?? "");
        Assert.Matches("^[A-Z]{2}-[0-9]{2}-[0-9]{2}$", room.Room3.CoordinatesCode);
        Assert.Contains(
            (room.Room3.PowerTempMin, room.Room3.PowerTempMax, room.Room3.PowerVoltageMin, room.Room3.PowerVoltageMax),
            PowerVariants.All.Select(v => (v.TempMin, v.TempMax, v.VoltageMin, v.VoltageMax)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Я")]
    public void CreateRoom_RejectsInvalidName(string name)
    {
        var manager = CreateManager();

        var result = manager.CreateRoom(name, "conn");

        Assert.False(result.Success);
        Assert.Equal(NameError, result.Error);
        Assert.Null(result.RoomCode);
        Assert.Null(result.PlayerToken);
        Assert.Equal(PlayerRole.None, result.Role);
        Assert.Null(result.State);
    }

    [Fact]
    public void CreateRoom_RejectsNameLongerThan20Chars()
    {
        var manager = CreateManager();

        var result = manager.CreateRoom(new string('я', 21), "conn");

        Assert.False(result.Success);
        Assert.Equal(NameError, result.Error);
    }

    [Fact]
    public void CreateRoom_AcceptsNameAtLengthBounds()
    {
        var manager = CreateManager();

        Assert.True(manager.CreateRoom("ЯК", "c1").Success);
        Assert.True(manager.CreateRoom(new string('я', 20), "c2").Success);
    }

    [Fact]
    public void CreateRoom_TrimsName()
    {
        var manager = CreateManager();

        var result = manager.CreateRoom("  Ніколь  ", "conn");

        Assert.True(result.Success);
        Assert.Equal("Ніколь", result.State!.Player1!.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ABC")]
    [InlineData("ABCDE")]
    [InlineData("AB1C")]
    public void JoinRoom_RejectsInvalidCode(string code)
    {
        var manager = CreateManager();

        var result = manager.JoinRoom(code, "Другий", "conn");

        Assert.False(result.Success);
        Assert.Equal(CodeError, result.Error);
    }

    [Fact]
    public void JoinRoom_UnknownRoom()
    {
        var manager = CreateManager();

        var result = manager.JoinRoom("XMAS", "Другий", "conn");

        Assert.False(result.Success);
        Assert.Equal("Кімнату не знайдено.", result.Error);
    }

    [Fact]
    public void JoinRoom_RoomAlreadyFull()
    {
        var manager = CreateManager();
        var created = manager.CreateRoom("Створювач", "c1");
        manager.JoinRoom(created.RoomCode!, "Другий", "c2");

        var result = manager.JoinRoom(created.RoomCode!, "Третій", "c3");

        Assert.False(result.Success);
        Assert.Equal("Кімната вже заповнена.", result.Error);
    }

    [Fact]
    public void JoinRoom_GameAlreadyStarted()
    {
        var manager = CreateManager();
        var created = manager.CreateRoom("Створювач", "c1");
        Assert.True(manager.TryGetRoom(created.RoomCode!, out var room));

        lock (room.SyncLock)
        {
            room.Status = GameStatus.Won;
        }

        var result = manager.JoinRoom(created.RoomCode!, "Хтось", "c2");

        Assert.False(result.Success);
        Assert.Equal("Гра в цій кімнаті вже почалася.", result.Error);
    }

    [Fact]
    public void JoinRoom_StartsGameAndNormalizesCode()
    {
        var manager = CreateManager();
        var created = manager.CreateRoom("Створювач", "c1");
        var before = DateTime.UtcNow;

        var joined = manager.JoinRoom($" {created.RoomCode!.ToLowerInvariant()} ", "Другий", "c2");

        var after = DateTime.UtcNow;

        Assert.True(joined.Success);
        Assert.Null(joined.Error);
        Assert.Equal(created.RoomCode, joined.RoomCode);
        Assert.Equal(PlayerRole.Player2, joined.Role);
        Assert.NotNull(joined.PlayerToken);
        Assert.NotEqual(created.PlayerToken, joined.PlayerToken);

        Assert.True(manager.TryGetRoom(created.RoomCode!, out var room));
        Assert.Equal(GameStatus.InProgress, room.Status);
        Assert.Equal("Другий", room.Player2!.Name);
        Assert.Equal("c2", room.Player2.ConnectionId);
        Assert.InRange(room.StartedAtUtc!.Value, before, after);
        Assert.InRange(room.EndsAtUtc!.Value, before.AddMinutes(30), after.AddMinutes(30));

        Assert.NotNull(joined.State);
        Assert.Equal(GameStatus.InProgress, joined.State!.Status);
        Assert.Equal(1800, joined.State.RemainingSeconds);
        Assert.Equal(0, joined.State.ElapsedSeconds);
    }
}
