using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>Прямі викликання замість хабу: ролі всіх чотирьох дій, невідомі
/// дії та дії іншої кімнати (семантика ActionContract.md §1.2 — хаб у грі
/// відсіює їх раніше, тут перевіряємо поведінку самого хендлера).</summary>
public partial class Room2PuzzleHandlerTests
{
    [Theory]
    [InlineData(Pack, PlayerRole.Player2)]
    [InlineData(Send, PlayerRole.Player2)]
    [InlineData(Open, PlayerRole.Player1)]
    [InlineData(Unlock, PlayerRole.Player2)]
    public void WrongRole_ForEveryAction_Rejects(string actionType, PlayerRole role)
    {
        var room = NewRoom();

        var result = Act(room, actionType, role);

        Assert.False(result.Caller.Success);
        Assert.Equal(RoleError, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Null(result.Partner);
    }

    [Theory]
    [InlineData("R9_FOO")]
    [InlineData("")]
    [InlineData("r2_pack_gift")]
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
    [InlineData("R1_SET_CLOCK")]
    [InlineData("R3_PRESS_LAUNCH")]
    public void ActionOfAnotherRoom_ReturnsCurrentlyUnavailable(string actionType)
    {
        var room = NewRoom();

        var result = Act(room, actionType, PlayerRole.Player1);

        Assert.False(result.Caller.Success);
        Assert.Equal(WrongRoomAction, result.Caller.Message);
    }
}
