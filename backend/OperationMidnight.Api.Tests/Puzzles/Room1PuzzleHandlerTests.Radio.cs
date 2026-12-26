using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>Радіо (<c>R1_TUNE_RADIO</c>, ActionContract.md §5): гейт
/// <c>isDrawerOpen</c>, межа влучення, діапазон 88.0..108.0, нотатка без
/// дублікатів, роль P2. Гейт перевіряється ПІСЛЯ payload/діапазону, тому
/// тести невалідного payload і хибної ролі лишаються на <c>NewRoom()</c>.</summary>
public partial class Room1PuzzleHandlerTests
{
    [Fact]
    public void TuneRadio_ExactTarget_SolvesAndAddsNote()
    {
        var room = RoomWithSolvedGarland();

        var result = Act(room, Tune, PlayerRole.Player2, "{\"frequency\":104.5}");

        Assert.True(result.Caller.Success);
        Assert.Equal("Частота 104.5 FM! Куранти пробили 03:45.", result.Caller.Message);
        Assert.Equal("success", result.Caller.Sound);
        Assert.Null(result.Partner);
        Assert.True(room.Room1.IsRadioSolved);
        Assert.Equal(new[] { RadioNote }, room.SharedNotes);
    }

    [Fact]
    public void TuneRadio_JustInsideTolerance_Hits()
    {
        var room = RoomWithSolvedGarland();

        var result = Act(room, Tune, PlayerRole.Player2, "{\"frequency\":104.509}");

        Assert.True(result.Caller.Success);
        Assert.Equal("Частота 104.5 FM! Куранти пробили 03:45.", result.Caller.Message);
        Assert.True(room.Room1.IsRadioSolved);
        Assert.Single(room.SharedNotes);
    }

    [Fact]
    public void TuneRadio_AtToleranceEdge_MissesAndUpdatesFrequency()
    {
        var room = RoomWithSolvedGarland();

        var result = Act(room, Tune, PlayerRole.Player2, "{\"frequency\":104.51}");

        Assert.False(result.Caller.Success);
        Assert.Equal("Лише шум ефіру…", result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.False(room.Room1.IsRadioSolved);
        Assert.Equal(104.51, room.Room1.RadioFrequency, 10);
        Assert.Empty(room.SharedNotes);
    }

    [Theory]
    [InlineData("{\"frequency\":87.9}")]
    [InlineData("{\"frequency\":108.1}")]
    [InlineData("{\"frequency\":\"104.5\"}")]
    [InlineData("{\"frequency\":null}")]
    [InlineData("{}")]
    [InlineData("104.5")]
    [InlineData("[]")]
    public void TuneRadio_InvalidPayload_ReturnsInvalidData(string payloadJson)
    {
        var room = NewRoom();

        var result = Act(room, Tune, PlayerRole.Player2, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal(InvalidData, result.Caller.Message);
        Assert.Equal(88.0, room.Room1.RadioFrequency);
        Assert.False(room.Room1.IsRadioSolved);
    }

    [Theory]
    [InlineData("{\"frequency\":88.0}")]
    [InlineData("{\"frequency\":108.0}")]
    public void TuneRadio_RangeBoundsAreInclusive(string payloadJson)
    {
        var room = RoomWithSolvedGarland();

        var result = Act(room, Tune, PlayerRole.Player2, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal("Лише шум ефіру…", result.Caller.Message);
    }

    [Fact]
    public void TuneRadio_AfterSolved_InfoWithoutDuplicateNote()
    {
        var room = RoomWithSolvedGarland();
        Act(room, Tune, PlayerRole.Player2, "{\"frequency\":104.5}");

        var repeat = Act(room, Tune, PlayerRole.Player2, "{\"frequency\":104.5}");
        Assert.True(repeat.Caller.Success);
        Assert.Equal("Куранти пробили 03:45.", repeat.Caller.Message);
        Assert.Null(repeat.Caller.Sound);

        var other = Act(room, Tune, PlayerRole.Player2, "{\"frequency\":90.0}");
        Assert.True(other.Caller.Success);
        Assert.Equal("Куранти пробили 03:45.", other.Caller.Message);

        Assert.Single(room.SharedNotes);
        Assert.Equal(RadioNote, room.SharedNotes[0]);
        Assert.Equal(104.5, room.Room1.RadioFrequency);
    }

    [Fact]
    public void TuneRadio_WrongRole_DoesNotChangeState()
    {
        var room = NewRoom();

        var result = Act(room, Tune, PlayerRole.Player1, "{\"frequency\":104.5}");

        Assert.False(result.Caller.Success);
        Assert.Equal(RoleError, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Equal(88.0, room.Room1.RadioFrequency);
        Assert.False(room.Room1.IsRadioSolved);
        Assert.Empty(room.SharedNotes);
    }

    [Fact]
    public void TuneRadio_DrawerClosed_GateRejects()
    {
        // Гейт isDrawerOpen (§5): без відкритої шухляди навіть вірну частоту
        // відхилено канонічним текстом; стан не змінюється.
        var room = NewRoom();

        var result = Act(room, Tune, PlayerRole.Player2, "{\"frequency\":104.5}");

        Assert.False(result.Caller.Success);
        Assert.Equal(RadioGate, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Equal(88.0, room.Room1.RadioFrequency);
        Assert.False(room.Room1.IsRadioSolved);
        Assert.Empty(room.SharedNotes);
    }

    [Fact]
    public void TuneRadio_GateOnly_BlocksMissToo()
    {
        // Гейт передує перевірці влучення: хибна частота теж відхиляється
        // текстом гейта (не «Лише шум ефіру…»); RadioFrequency не оновлюється.
        var room = NewRoom();

        var result = Act(room, Tune, PlayerRole.Player2, "{\"frequency\":90.0}");

        Assert.False(result.Caller.Success);
        Assert.Equal(RadioGate, result.Caller.Message);
        Assert.Equal(88.0, room.Room1.RadioFrequency);
    }
}
