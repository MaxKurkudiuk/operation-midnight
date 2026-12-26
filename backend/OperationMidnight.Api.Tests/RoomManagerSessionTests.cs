using Microsoft.Extensions.Options;
using OperationMidnight.Api.Models;
using OperationMidnight.Api.Services;

namespace OperationMidnight.Api.Tests;

public class RoomManagerSessionTests
{
    private static RoomManager CreateManager(double roomTtlHours = 2) =>
        new(Options.Create(new GameOptions { RoomTtlHours = roomTtlHours }));

    [Theory]
    [InlineData(GameStatus.WaitingForPlayers)]
    [InlineData(GameStatus.InProgress)]
    [InlineData(GameStatus.Won)]
    [InlineData(GameStatus.Lost)]
    public void Reconnect_WorksForAnyStatus(GameStatus status)
    {
        var manager = CreateManager();
        var created = manager.CreateRoom("Створювач", "c1");
        Assert.True(manager.TryGetRoom(created.RoomCode!, out var room));

        lock (room.SyncLock)
        {
            room.Status = status;
        }

        var result = manager.Reconnect(created.RoomCode!, created.PlayerToken!, "c2");

        Assert.True(result.Success);
        Assert.Null(result.Error);
        Assert.Equal(PlayerRole.Player1, result.Role);
        Assert.Equal(created.PlayerToken, result.PlayerToken);
        Assert.Equal("c2", room.Player1!.ConnectionId);
        Assert.True(room.Player1.IsConnected);
        Assert.NotNull(result.State);
        Assert.Equal(status, result.State!.Status);
    }

    [Fact]
    public void Reconnect_Player2AfterDisconnect()
    {
        var manager = CreateManager();
        var created = manager.CreateRoom("Створювач", "c1");
        var joined = manager.JoinRoom(created.RoomCode!, "Другий", "c2");
        Assert.NotNull(manager.HandleDisconnect("c2"));

        var result = manager.Reconnect(created.RoomCode!, joined.PlayerToken!, "c9");

        Assert.True(result.Success);
        Assert.Equal(PlayerRole.Player2, result.Role);
        Assert.True(manager.TryGetRoom(created.RoomCode!, out var room));
        Assert.Equal("c9", room.Player2!.ConnectionId);
        Assert.True(room.Player2.IsConnected);
    }

    [Fact]
    public void Reconnect_UnknownToken()
    {
        var manager = CreateManager();
        var created = manager.CreateRoom("Створювач", "c1");

        var result = manager.Reconnect(created.RoomCode!, "неіснуючий-токен", "c2");

        Assert.False(result.Success);
        Assert.Equal("Сесію не знайдено.", result.Error);
        Assert.Null(result.RoomCode);
        Assert.Null(result.PlayerToken);
        Assert.Equal(PlayerRole.None, result.Role);
        Assert.Null(result.State);
    }

    [Fact]
    public void Reconnect_UnknownRoom()
    {
        var manager = CreateManager();

        var result = manager.Reconnect("ZXQW", "токен", "c2");

        Assert.False(result.Success);
        Assert.Equal("Кімнату не знайдено.", result.Error);
    }

    [Theory]
    [InlineData("AB")]
    [InlineData("ABCDEF")]
    [InlineData("1234")]
    public void Reconnect_RejectsInvalidCode(string code)
    {
        var manager = CreateManager();

        var result = manager.Reconnect(code, "токен", "c2");

        Assert.False(result.Success);
        Assert.Equal("Код кімнати — 4 латинські літери.", result.Error);
    }

    [Fact]
    public void HandleDisconnect_MarksPlayerOffline()
    {
        var manager = CreateManager();
        var created = manager.CreateRoom("Створювач", "c1");
        manager.JoinRoom(created.RoomCode!, "Другий", "c2");

        var room = manager.HandleDisconnect("c2");

        Assert.NotNull(room);
        Assert.Equal(created.RoomCode, room!.RoomCode);
        Assert.False(room.Player2!.IsConnected);
        Assert.True(room.Player1!.IsConnected);
    }

    [Fact]
    public void HandleDisconnect_IgnoresStaleConnectionId()
    {
        var manager = CreateManager();
        var created = manager.CreateRoom("Створювач", "c1");
        manager.Reconnect(created.RoomCode!, created.PlayerToken!, "c2");

        var room = manager.HandleDisconnect("c1");

        Assert.Null(room);
        Assert.True(manager.TryGetRoom(created.RoomCode!, out var current));
        Assert.Equal("c2", current.Player1!.ConnectionId);
        Assert.True(current.Player1.IsConnected);
    }

    [Fact]
    public void HandleDisconnect_UnknownConnectionReturnsNull()
    {
        var manager = CreateManager();
        manager.CreateRoom("Створювач", "c1");

        Assert.Null(manager.HandleDisconnect("невідоме-з'єднання"));
    }

    [Fact]
    public void RemoveExpiredRooms_RemovesOnlyExpired()
    {
        var manager = CreateManager(roomTtlHours: 2);
        var fresh = manager.CreateRoom("Свіжий", "c1");
        var old = manager.CreateRoom("Старий", "c2");
        var borderline = manager.CreateRoom("На межі", "c3");

        Assert.True(manager.TryGetRoom(old.RoomCode!, out var oldRoom));
        lock (oldRoom.SyncLock)
        {
            oldRoom.CreatedAtUtc = DateTime.UtcNow.AddHours(-3);
        }

        Assert.True(manager.TryGetRoom(borderline.RoomCode!, out var borderlineRoom));
        lock (borderlineRoom.SyncLock)
        {
            borderlineRoom.CreatedAtUtc = DateTime.UtcNow.AddMinutes(-119);
        }

        manager.RemoveExpiredRooms();

        Assert.True(manager.TryGetRoom(fresh.RoomCode!, out _));
        Assert.True(manager.TryGetRoom(borderline.RoomCode!, out _));
        Assert.False(manager.TryGetRoom(old.RoomCode!, out _));
    }

    [Fact]
    public void TryGetRoom_NormalizesCodeAndRejectsInvalid()
    {
        var manager = CreateManager();
        var created = manager.CreateRoom("Створювач", "c1");
        var code = created.RoomCode!;

        Assert.True(manager.TryGetRoom(code, out var direct));
        Assert.Equal(code, direct.RoomCode);
        Assert.True(manager.TryGetRoom(code.ToLowerInvariant(), out var lower));
        Assert.Equal(code, lower.RoomCode);
        Assert.True(manager.TryGetRoom($" {code.ToLowerInvariant()} ", out _));
        Assert.False(manager.TryGetRoom("ABC", out _));
        Assert.False(manager.TryGetRoom("ABC1", out _));
        Assert.False(manager.TryGetRoom("", out _));
    }

    [Fact]
    public void FindRoleByToken_ResolvesRoles()
    {
        var manager = CreateManager();
        var created = manager.CreateRoom("Створювач", "c1");
        var joined = manager.JoinRoom(created.RoomCode!, "Другий", "c2");
        Assert.True(manager.TryGetRoom(created.RoomCode!, out var room));

        Assert.Equal(PlayerRole.Player1, manager.FindRoleByToken(room, created.PlayerToken!));
        Assert.Equal(PlayerRole.Player2, manager.FindRoleByToken(room, joined.PlayerToken!));
        Assert.Equal(PlayerRole.None, manager.FindRoleByToken(room, "abra-kastra"));
    }
}
