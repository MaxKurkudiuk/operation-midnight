using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>Прямі викликання замість хабу: ролі всіх трьох дій, невідомі
/// дії та дії іншої кімнати (семантика ActionContract.md §1.2 — хаб у грі
/// відсіює їх раніше, тут перевіряємо поведінку самого хендлера).</summary>
public partial class Room3PuzzleHandlerTests
{
    [Theory]
    [InlineData(Toggle, PlayerRole.Player1)] // тумблери — лише P2
    [InlineData(Coordinates, PlayerRole.Player2)] // навігатор — лише P1
    [InlineData(Launch, PlayerRole.None)] // ПУСК — обидві ролі; інша — захисно
    public void WrongRole_ForEveryAction_Rejects(string actionType, PlayerRole role)
    {
        var room = ReadyRoom();

        var result = Act(room, actionType, role);

        Assert.False(result.Caller.Success);
        Assert.Equal(RoleError, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Null(result.Partner);
        Assert.Null(room.Room3.Player1LaunchAtUtc);
        Assert.Null(room.Room3.Player2LaunchAtUtc);
    }

    [Theory]
    [InlineData("R9_FOO")]
    [InlineData("")]
    [InlineData("r3_toggle_switch")]
    public void UnknownActionType_ReturnsUnknownAction(string actionType)
    {
        var room = NewRoom();

        var result = Act(room, actionType, PlayerRole.Player1);

        Assert.False(result.Caller.Success);
        Assert.Equal(UnknownAction, result.Caller.Message);
        Assert.Equal(1, room.CurrentRoomIndex);
    }

    [Theory]
    [InlineData("R1_TUNE_RADIO")]
    [InlineData("R2_PACK_GIFT")]
    [InlineData("R2_UNLOCK_GARAGE")]
    public void ActionOfAnotherRoom_ReturnsCurrentlyUnavailable(string actionType)
    {
        var room = NewRoom();

        var result = Act(room, actionType, PlayerRole.Player1);

        Assert.False(result.Caller.Success);
        Assert.Equal(WrongRoomAction, result.Caller.Message);
    }
}
