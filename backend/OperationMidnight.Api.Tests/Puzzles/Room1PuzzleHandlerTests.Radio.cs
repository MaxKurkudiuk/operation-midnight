using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>Радіо (<c>R1_TUNE_RADIO</c>, ActionContract.md §5): гейт
/// <c>isDrawerOpen</c>, межа влучення, діапазон 88.0..100.0, цільова частота
/// — випадкова на кожну гру (§6), нотатка без дублікатів, роль P2. Гейт
/// перевіряється ПІСЛЯ payload/діапазону, тому тести невалідного payload і
/// хибної ролі лишаються на <c>NewRoom()</c>.</summary>
public partial class Room1PuzzleHandlerTests
{
    /// <summary>Payload із дефолтною ціллю 98.5 (літерал — без культури).</summary>
    private const string TargetPayload = "{\"frequency\":98.5}";

    [Fact]
    public void TuneRadio_ExactTarget_SolvesAndAddsNote()
    {
        var room = RoomWithSolvedGarland(); // дефолтна ціль 98.5

        var result = Act(room, Tune, PlayerRole.Player2, TargetPayload);

        Assert.True(result.Caller.Success);
        Assert.Equal($"Частота {Freq(DefaultRadioTarget)} FM! Куранти пробили 03:45.", result.Caller.Message);
        Assert.Equal("success", result.Caller.Sound);
        Assert.Null(result.Partner);
        Assert.True(room.Room1.IsRadioSolved);
        Assert.Equal(new[] { RadioNote(DefaultRadioTarget) }, room.SharedNotes);
    }

    [Fact]
    public void TuneRadio_CustomRoomTarget_UsesRoomValue()
    {
        // Ціль випадкова на кожну гру (§6): кімната з власною ціллю вирішується
        // саме нею; текст і нотатка — з цільовою частотою кімнати.
        var room = RoomWithSolvedGarland();
        room.Room1.RadioTargetFrequency = 92.0;

        var result = Act(room, Tune, PlayerRole.Player2, "{\"frequency\":92.0}");

        Assert.True(result.Caller.Success);
        Assert.Equal("Частота 92.0 FM! Куранти пробили 03:45.", result.Caller.Message);
        Assert.True(room.Room1.IsRadioSolved);
        Assert.Equal(new[] { RadioNote(92.0) }, room.SharedNotes);
    }

    [Fact]
    public void TuneRadio_NullTarget_DefensiveNoiseOnly()
    {
        // Захисна гілка хендлера: пуста ціль неможлива в реальній кімнаті
        // (її ставиться фабрика CreateRoom1State) — жоден збіг, лише шум,
        // стан не псується.
        var room = RoomWithSolvedGarland();
        room.Room1.RadioTargetFrequency = null;

        var result = Act(room, Tune, PlayerRole.Player2, TargetPayload);

        Assert.False(result.Caller.Success);
        Assert.Equal("Лише шум ефіру…", result.Caller.Message);
        Assert.False(room.Room1.IsRadioSolved);
        Assert.Empty(room.SharedNotes);
    }

    [Fact]
    public void TuneRadio_CustomClockTarget_NoteAndMessageWithRoomTime()
    {
        // Час курантів випадковий на кожну гру (§6): нотатка і текст —
        // з цільовим часом кімнати.
        var room = RoomWithSolvedGarland();
        room.Room1.ClockTarget = "21:15";

        var result = Act(room, Tune, PlayerRole.Player2, TargetPayload);

        Assert.True(result.Caller.Success);
        Assert.Equal("Частота 98.5 FM! Куранти пробили 21:15.", result.Caller.Message);
        Assert.Equal(new[] { RadioNote(DefaultRadioTarget, "21:15") }, room.SharedNotes);
    }

    [Fact]
    public void TuneRadio_JustInsideTolerance_Hits()
    {
        var room = RoomWithSolvedGarland();

        var result = Act(room, Tune, PlayerRole.Player2, "{\"frequency\":98.509}");

        Assert.True(result.Caller.Success);
        Assert.Equal($"Частота {Freq(DefaultRadioTarget)} FM! Куранти пробили 03:45.", result.Caller.Message);
        Assert.True(room.Room1.IsRadioSolved);
        Assert.Single(room.SharedNotes);
    }

    [Fact]
    public void TuneRadio_AtToleranceEdge_MissesAndUpdatesFrequency()
    {
        var room = RoomWithSolvedGarland();

        var result = Act(room, Tune, PlayerRole.Player2, "{\"frequency\":98.51}");

        Assert.False(result.Caller.Success);
        Assert.Equal("Лише шум ефіру…", result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.False(room.Room1.IsRadioSolved);
        Assert.Equal(98.51, room.Room1.RadioFrequency, 10);
        Assert.Empty(room.SharedNotes);
    }

    [Theory]
    [InlineData("{\"frequency\":87.9}")]
    [InlineData("{\"frequency\":100.1}")]
    [InlineData("{\"frequency\":\"98.5\"}")]
    [InlineData("{\"frequency\":null}")]
    [InlineData("{}")]
    [InlineData("98.5")]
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
    [InlineData("{\"frequency\":100.0}")]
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
        Act(room, Tune, PlayerRole.Player2, TargetPayload);

        var repeat = Act(room, Tune, PlayerRole.Player2, TargetPayload);
        Assert.True(repeat.Caller.Success);
        Assert.Equal("Куранти пробили 03:45.", repeat.Caller.Message);
        Assert.Null(repeat.Caller.Sound);

        var other = Act(room, Tune, PlayerRole.Player2, "{\"frequency\":90.0}");
        Assert.True(other.Caller.Success);
        Assert.Equal("Куранти пробили 03:45.", other.Caller.Message);

        Assert.Single(room.SharedNotes);
        Assert.Equal(RadioNote(DefaultRadioTarget), room.SharedNotes[0]);
        Assert.Equal(DefaultRadioTarget, room.Room1.RadioFrequency);
    }

    [Fact]
    public void TuneRadio_WrongRole_DoesNotChangeState()
    {
        var room = NewRoom();

        var result = Act(room, Tune, PlayerRole.Player1, TargetPayload);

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

        var result = Act(room, Tune, PlayerRole.Player2, TargetPayload);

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
