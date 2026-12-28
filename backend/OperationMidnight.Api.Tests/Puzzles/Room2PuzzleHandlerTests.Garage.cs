using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>Двері гаража (<c>R2_UNLOCK_GARAGE</c>, ActionContract.md §5):
/// гейт <c>isPackageOpened</c>, код кімнати (випадковий на кожну гру, §6) з
/// <c>Trim()</c>, перехід у Кімнату 3, роль P1.</summary>
public partial class Room2PuzzleHandlerTests
{
    private const string GarageGate = "Замок не реагує. Схоже, потрібен код із капсули.";

    /// <summary>Код, який гарантовано відрізняється від коду кімнати.</summary>
    private static string WrongCode(string roomCode) => roomCode == "1111" ? "2222" : "1111";

    private static GameRoom RoomInRoom2()
    {
        var room = NewRoom();
        room.CurrentRoomIndex = 2;
        return room;
    }

    private static GameRoom RoomWithOpenedCapsuleInRoom2()
    {
        var room = RoomWithOpenedCapsule();
        room.CurrentRoomIndex = 2;
        return room;
    }

    [Fact]
    public void UnlockGarage_CorrectCodeBeforeOpened_GateRejects()
    {
        // Гейт передує порівнянню коду: навіть вірний код кімнати відхиляється,
        // доки капсула не відкрита; CurrentRoomIndex не змінюється.
        var room = RoomInRoom2();
        var code = room.Room2.GarageCode!;

        var result = Act(room, Unlock, PlayerRole.Player1, $"{{\"code\":\"{code}\"}}");

        Assert.False(result.Caller.Success);
        Assert.Equal(GarageGate, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Equal(2, room.CurrentRoomIndex);
    }

    [Fact]
    public void UnlockGarage_AfterOpened_TrimmedCode_MovesToRoom3()
    {
        var room = RoomWithOpenedCapsuleInRoom2();
        var code = room.Room2.GarageCode!;

        var result = Act(room, Unlock, PlayerRole.Player1, $"{{\"code\":\" {code} \"}}");

        Assert.True(result.Caller.Success);
        Assert.Equal("Код прийнято! Двері гаража відчинено.", result.Caller.Message);
        Assert.Equal("success", result.Caller.Sound);
        Assert.Equal(3, room.CurrentRoomIndex);
        Assert.True(room.Room2.IsPackageOpened); // стан кімнат не скидується
    }

    [Fact]
    public void UnlockGarage_WrongCode_AfterOpened_Error()
    {
        var room = RoomWithOpenedCapsuleInRoom2();

        var result = Act(room, Unlock, PlayerRole.Player1,
            $"{{\"code\":\"{WrongCode(room.Room2.GarageCode!)}\"}}");

        Assert.False(result.Caller.Success);
        Assert.Equal("Невірний код.", result.Caller.Message);
        Assert.Equal("error", result.Caller.Sound);
        Assert.Equal(2, room.CurrentRoomIndex);
    }

    [Theory]
    [InlineData("{\"code\":\"\"}")]
    [InlineData("{\"code\":\"   \"}")]
    [InlineData("{\"code\":\"\\t\"}")]
    public void UnlockGarage_EmptyCode_AskedForCode_EvenBeforeCapsule(string payloadJson)
    {
        // Перевірка порожнього коду — ПЕРЕД гейтом капсули (рядок §5).
        var room = RoomInRoom2();

        var result = Act(room, Unlock, PlayerRole.Player1, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal("Введіть код.", result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Equal(2, room.CurrentRoomIndex);
    }

    [Theory]
    [InlineData("{\"code\":2027}")]
    [InlineData("{\"code\":null}")]
    [InlineData("{\"code\":[\"2027\"]}")]
    [InlineData("{\"code\":{\"value\":\"2027\"}}")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("null")]
    public void UnlockGarage_InvalidPayload_ReturnsInvalidData(string payloadJson)
    {
        var room = RoomWithOpenedCapsuleInRoom2();

        var result = Act(room, Unlock, PlayerRole.Player1, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal(InvalidData, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Equal(2, room.CurrentRoomIndex);
    }
}
