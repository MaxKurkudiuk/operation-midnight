using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using OperationMidnight.Api.Models;
using OperationMidnight.Api.Puzzles;
using OperationMidnight.Api.Services;

namespace OperationMidnight.Api.Tests;

public class RoomStateProjectorTests
{
    private static readonly DateTime ReferenceUtc = new(2026, 12, 24, 20, 0, 0, DateTimeKind.Utc);

    private static GameRoom CreateRoom(GameStatus status) => new()
    {
        RoomCode = "XMAS",
        Status = status,
        RoundMinutes = 30,
        CreatedAtUtc = ReferenceUtc.AddMinutes(-40),
        Player1 = new PlayerInfo { Name = "Ніколь", Token = "token-p1", ConnectionId = "conn-1", IsConnected = true },
        Player2 = new PlayerInfo { Name = "Максим", Token = "token-p2", ConnectionId = "conn-2", IsConnected = false },
    };

    private static GameRoom CreateTimedRoom(GameStatus status)
    {
        var room = CreateRoom(status);
        room.StartedAtUtc = ReferenceUtc;
        room.EndsAtUtc = ReferenceUtc.AddMinutes(30);
        return room;
    }

    [Fact]
    public void WaitingForPlayers_FullRoundAndZeroElapsed()
    {
        var room = CreateRoom(GameStatus.WaitingForPlayers);

        var dto = RoomStateProjector.ToDto(room, ReferenceUtc);

        Assert.Equal(1800, dto.RemainingSeconds);
        Assert.Equal(0, dto.ElapsedSeconds);
        Assert.Equal(GameStatus.WaitingForPlayers, dto.Status);
        Assert.Equal("XMAS", dto.RoomCode);
        Assert.Equal(1, dto.CurrentRoomIndex);
    }

    [Fact]
    public void InProgress_RemainingCeiledElapsedFloored()
    {
        var room = CreateTimedRoom(GameStatus.InProgress);

        var dto = RoomStateProjector.ToDto(room, ReferenceUtc.AddSeconds(100.5));

        Assert.Equal(1700, dto.RemainingSeconds);
        Assert.Equal(100, dto.ElapsedSeconds);
    }

    [Fact]
    public void InProgress_RemainingDoesNotGoNegative()
    {
        var room = CreateTimedRoom(GameStatus.InProgress);

        var dto = RoomStateProjector.ToDto(room, ReferenceUtc.AddMinutes(31));

        Assert.Equal(0, dto.RemainingSeconds);
        Assert.Equal(1860, dto.ElapsedSeconds);
    }

    [Fact]
    public void Won_TimeIsFrozenAtFinishedAtUtc()
    {
        var room = CreateTimedRoom(GameStatus.Won);
        room.FinishedAtUtc = ReferenceUtc.AddMinutes(10);

        var first = RoomStateProjector.ToDto(room, ReferenceUtc.AddMinutes(25));
        var later = RoomStateProjector.ToDto(room, ReferenceUtc.AddHours(2));

        Assert.Equal(1200, first.RemainingSeconds);
        Assert.Equal(600, first.ElapsedSeconds);
        Assert.Equal(first.RemainingSeconds, later.RemainingSeconds);
        Assert.Equal(first.ElapsedSeconds, later.ElapsedSeconds);
    }

    [Fact]
    public void Lost_TimeIsFrozenAtEndsAtUtc()
    {
        var room = CreateTimedRoom(GameStatus.Lost);
        room.FinishedAtUtc = room.EndsAtUtc;

        var dto = RoomStateProjector.ToDto(room, ReferenceUtc.AddHours(3));

        Assert.Equal(0, dto.RemainingSeconds);
        Assert.Equal(1800, dto.ElapsedSeconds);
    }

    [Fact]
    public void Dto_SerializesAsCamelCaseStringEnumsWithoutSecrets()
    {
        var room = CreateTimedRoom(GameStatus.InProgress);
        room.CurrentRoomIndex = 2;
        room.Room1.GarlandSequence.Add("Red");
        room.AddSharedNote("Радіо 104.5 FM: куранти пробили 03:45");

        var dto = RoomStateProjector.ToDto(room, ReferenceUtc);
        var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter() },
        });

        Assert.Contains("\"roomCode\":\"XMAS\"", json);
        Assert.Contains("\"status\":\"InProgress\"", json);
        Assert.Contains("\"currentRoomIndex\":2", json);
        Assert.Contains("\"player1\":{\"name\":\"Ніколь\",\"isConnected\":true}", json);
        Assert.Contains("\"player2\":{\"name\":\"Максим\",\"isConnected\":false}", json);
        Assert.Contains("\"garlandSequence\":[\"Red\"]", json);
        Assert.Contains("\"player1LaunchPressed\":false", json);

        var lower = json.ToLowerInvariant();
        Assert.DoesNotContain("token", lower);
        Assert.DoesNotContain("connectionid", lower);
        Assert.DoesNotContain("launchat", lower);
    }

    [Fact]
    public void Dto_CopiesCollectionsSoLaterChangesDoNotLeak()
    {
        var room = CreateTimedRoom(GameStatus.InProgress);
        room.Room1.GarlandSequence.Add("Red");
        room.AddSharedNote("перша нотатка");
        room.Room2.GiftOrders.Add(new GiftOrder("Оленка", 1.2, "Red", "Snowflake"));
        room.Room2.LetterArchive.Add(new LetterEntry("Богдан", "Gold", "Snowflake"));
        room.Room3.GeneratorSwitches[0] = true;

        var dto = RoomStateProjector.ToDto(room, ReferenceUtc);

        room.Room1.GarlandSequence.Add("Blue");
        room.AddSharedNote("друга нотатка");
        room.Room2.GiftOrders.Add(new GiftOrder("Максим", 3.5, "Gold", "Star"));
        room.Room2.LetterArchive.Add(new LetterEntry("Даринка", "Red", "Star"));
        room.Room3.GeneratorSwitches[0] = false;
        room.Room3.GeneratorSwitches[1] = true;

        Assert.Equal(new[] { "Red" }, dto.Room1.GarlandSequence);
        Assert.Equal(new[] { "перша нотатка" }, dto.SharedNotes);
        Assert.Single(dto.Room2.GiftOrders);
        Assert.Single(dto.Room2.LetterArchive);
        Assert.Equal(new[] { true, false, false, false }, dto.Room3.GeneratorSwitches);
        Assert.NotSame(room.Room3.GeneratorSwitches, dto.Room3.GeneratorSwitches);
    }

    [Fact]
    public void Dto_Room2ListsAreCopies_MutatingDtoDoesNotAffectRoom()
    {
        var room = CreateRoom(GameStatus.InProgress);
        room.Room2 = GameRules.CreateRoom2State();

        var dto = RoomStateProjector.ToDto(room, ReferenceUtc);

        Assert.Equal(3, dto.Room2.GiftOrders.Count);
        Assert.Equal(8, dto.Room2.LetterArchive.Count);
        Assert.NotSame(room.Room2.GiftOrders, dto.Room2.GiftOrders);
        Assert.NotSame(room.Room2.LetterArchive, dto.Room2.LetterArchive);

        dto.Room2.GiftOrders.Add(new GiftOrder("Хтось", 1.0, "Red", "Star"));
        dto.Room2.LetterArchive.Add(new LetterEntry("Хтось", "Red", "Star"));

        Assert.Equal(GameRules.GiftOrders, room.Room2.GiftOrders);
        Assert.Equal(GameRules.LetterArchive, room.Room2.LetterArchive);
    }

    [Fact]
    public void Dto_Player2IsNullUntilJoined()
    {
        var room = CreateRoom(GameStatus.WaitingForPlayers);
        room.Player2 = null;

        var dto = RoomStateProjector.ToDto(room, ReferenceUtc);

        Assert.NotNull(dto.Player1);
        Assert.Null(dto.Player2);
    }
}
