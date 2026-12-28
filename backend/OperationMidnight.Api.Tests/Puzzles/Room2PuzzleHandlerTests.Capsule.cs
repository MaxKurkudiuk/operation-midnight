using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>Пневмопошта (<c>R2_SEND_TUBE</c> / <c>R2_OPEN_PACKAGE</c>,
/// ActionContract.md §5): гейт <c>packedGiftsCount == 3</c>, відправлення
/// і відкриття капсули, нотатка лише один раз, ролі P1/P2.</summary>
public partial class Room2PuzzleHandlerTests
{
    private static GameRoom RoomWithSentCapsule()
    {
        var room = RoomWithAllGiftsPacked();
        Act(room, Send, PlayerRole.Player1);
        return room;
    }

    private static GameRoom RoomWithOpenedCapsule()
    {
        var room = RoomWithSentCapsule();
        Act(room, Open, PlayerRole.Player2);
        return room;
    }

    // --- Відправлення (R2_SEND_TUBE, P1) ---

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void SendTube_BeforeAllPacked_GateRejects(int packedCount)
    {
        var room = NewRoom();
        room.Room2.PackedGiftsCount = packedCount;

        var result = Act(room, Send, PlayerRole.Player1);

        Assert.False(result.Caller.Success);
        Assert.Equal("Спочатку запакуйте всі 3 подарунки.", result.Caller.Message);
        Assert.Equal("error", result.Caller.Sound);
        Assert.False(room.Room2.IsPackageSent);
    }

    [Fact]
    public void SendTube_AllPacked_SendsCapsule()
    {
        var room = RoomWithAllGiftsPacked();

        var result = Act(room, Send, PlayerRole.Player1);

        Assert.True(result.Caller.Success);
        Assert.Equal("Капсулу відправлено пневмопоштою!", result.Caller.Message);
        Assert.Equal("success", result.Caller.Sound);
        Assert.True(room.Room2.IsPackageSent);
    }

    [Fact]
    public void SendTube_Repeat_InfoWithoutChanges()
    {
        var room = RoomWithSentCapsule();

        var repeat = Act(room, Send, PlayerRole.Player1);

        Assert.True(repeat.Caller.Success);
        Assert.Equal("Капсулу вже відправлено.", repeat.Caller.Message);
        Assert.Null(repeat.Caller.Sound);
        Assert.True(room.Room2.IsPackageSent);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("5")]
    [InlineData("null")]
    public void SendTube_InvalidPayload_ReturnsInvalidData(string payloadJson)
    {
        var room = RoomWithAllGiftsPacked();

        var result = Act(room, Send, PlayerRole.Player1, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal(InvalidData, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.False(room.Room2.IsPackageSent);
    }

    // --- Відкриття (R2_OPEN_PACKAGE, P2) ---

    [Fact]
    public void OpenPackage_BeforeSent_NotArrivedYet()
    {
        var room = RoomWithAllGiftsPacked();

        var result = Act(room, Open, PlayerRole.Player2);

        Assert.False(result.Caller.Success);
        Assert.Equal("Капсула ще не надійшла.", result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.False(room.Room2.IsPackageOpened);
        Assert.Empty(room.SharedNotes);
    }

    [Fact]
    public void OpenPackage_AfterSent_OpensAndAddsNote()
    {
        var room = RoomWithSentCapsule();
        var code = room.Room2.GarageCode!; // випадковий на кожну гру (§6)

        var result = Act(room, Open, PlayerRole.Player2);

        Assert.True(result.Caller.Success);
        Assert.Equal($"У капсулі перфокарта: код від гаража {code}.", result.Caller.Message);
        Assert.Equal("success", result.Caller.Sound);
        Assert.True(room.Room2.IsPackageOpened);
        Assert.Equal(new[] { CapsuleNote(code) }, room.SharedNotes);
    }

    [Fact]
    public void OpenPackage_Repeat_InfoSameTextWithoutSound()
    {
        // Повтор без звуку: текст той самий, що й перше відкриття; нотатка
        // додається лише один раз.
        var room = RoomWithOpenedCapsule();
        var code = room.Room2.GarageCode!;

        var repeat = Act(room, Open, PlayerRole.Player2);

        Assert.True(repeat.Caller.Success);
        Assert.Equal($"У капсулі перфокарта: код від гаража {code}.", repeat.Caller.Message);
        Assert.Null(repeat.Caller.Sound);
        Assert.True(room.Room2.IsPackageOpened);
        Assert.Single(room.SharedNotes);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("5")]
    [InlineData("null")]
    public void OpenPackage_InvalidPayload_ReturnsInvalidData(string payloadJson)
    {
        var room = RoomWithSentCapsule();

        var result = Act(room, Open, PlayerRole.Player2, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal(InvalidData, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.False(room.Room2.IsPackageOpened);
        Assert.Empty(room.SharedNotes);
    }
}
