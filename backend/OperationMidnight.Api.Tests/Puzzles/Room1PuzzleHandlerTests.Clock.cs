using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>Годинник (<c>R1_SET_CLOCK</c>, ActionContract.md §5): гейт
/// <c>isRadioSolved</c>, 03:45 → Кімната 2, валідація hour/minute.</summary>
public partial class Room1PuzzleHandlerTests
{
    [Fact]
    public void SetClock_WithoutRadio_BlockedByGate()
    {
        var room = NewRoom();

        var result = Act(room, Clock, PlayerRole.Player1, "{\"hour\":3,\"minute\":45}");

        Assert.False(result.Caller.Success);
        Assert.Equal("Спочатку дізнайтеся час із радіо.", result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Equal("12:00", room.Room1.ClockTime);
        Assert.Equal(1, room.CurrentRoomIndex);
    }

    [Fact]
    public void SetClock_CorrectTime_SolvesAndMovesToRoom2()
    {
        var room = RoomWithRadioSolved();
        room.Room1.IsGarlandSolved = true;
        room.Room1.IsDrawerOpen = true;

        var result = Act(room, Clock, PlayerRole.Player1, "{\"hour\":3,\"minute\":45}");

        Assert.True(result.Caller.Success);
        Assert.Equal("Годинник пробив 03:45! Двері до майстерні відчинено.", result.Caller.Message);
        Assert.Equal("success", result.Caller.Sound);
        Assert.True(room.Room1.IsClockSolved);
        Assert.Equal("03:45", room.Room1.ClockTime);
        Assert.Equal(2, room.CurrentRoomIndex);
        Assert.True(room.Room1.IsGarlandSolved); // стан кімнат не скидається
        Assert.True(room.Room1.IsDrawerOpen);
    }

    [Fact]
    public void SetClock_WrongTime_UpdatesClockTimeWithError()
    {
        var room = RoomWithRadioSolved();

        var result = Act(room, Clock, PlayerRole.Player1, "{\"hour\":7,\"minute\":5}");

        Assert.False(result.Caller.Success);
        Assert.Equal("Стрілки завмерли, але нічого не сталося.", result.Caller.Message);
        Assert.Equal("error", result.Caller.Sound);
        Assert.Equal("07:05", room.Room1.ClockTime);
        Assert.Equal(1, room.CurrentRoomIndex);
        Assert.False(room.Room1.IsClockSolved);
    }

    [Theory]
    [InlineData("{\"hour\":24,\"minute\":0}")]
    [InlineData("{\"hour\":-1,\"minute\":0}")]
    [InlineData("{\"hour\":0,\"minute\":60}")]
    [InlineData("{\"hour\":0,\"minute\":-1}")]
    [InlineData("{\"hour\":\"3\",\"minute\":45}")]
    [InlineData("{\"hour\":3.5,\"minute\":45}")]
    [InlineData("{\"hour\":3}")]
    [InlineData("{\"minute\":45}")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void SetClock_InvalidHourOrMinute_ReturnsInvalidData(string payloadJson)
    {
        var room = RoomWithRadioSolved();

        var result = Act(room, Clock, PlayerRole.Player1, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal(InvalidData, result.Caller.Message);
        Assert.Equal("12:00", room.Room1.ClockTime);
        Assert.Equal(1, room.CurrentRoomIndex);
    }

    [Fact]
    public void SetClock_CustomTarget_UsesRoomTime()
    {
        // Час курантів випадковий на кожну гру (§6): кімната з власним часом
        // вирішується саме ним; тексти — з цільовим часом кімнати.
        var room = RoomWithRadioSolved();
        room.Room1.ClockTarget = "17:30";

        // 17:45 ≠ 17:30 — хибний час після нормалізації «HH:mm».
        var wrong = Act(room, Clock, PlayerRole.Player1, "{\"hour\":17,\"minute\":45}");
        Assert.False(wrong.Caller.Success);
        Assert.Equal("Стрілки завмерли, але нічого не сталося.", wrong.Caller.Message);

        var result = Act(room, Clock, PlayerRole.Player1, "{\"hour\":17,\"minute\":30}");
        Assert.True(result.Caller.Success);
        Assert.Equal("Годинник пробив 17:30! Двері до майстерні відчинено.", result.Caller.Message);
        Assert.Equal("success", result.Caller.Sound);
        Assert.Equal(2, room.CurrentRoomIndex);

        var repeat = Act(room, Clock, PlayerRole.Player1, "{\"hour\":10,\"minute\":0}");
        Assert.True(repeat.Caller.Success);
        Assert.Equal("Годинник уже показує 17:30.", repeat.Caller.Message);
    }

    [Fact]
    public void SetClock_AfterSolved_InfoWithoutChanges()
    {
        var room = RoomWithRadioSolved();
        Act(room, Clock, PlayerRole.Player1, "{\"hour\":3,\"minute\":45}");

        var repeat = Act(room, Clock, PlayerRole.Player1, "{\"hour\":10,\"minute\":0}");

        Assert.True(repeat.Caller.Success);
        Assert.Equal("Годинник уже показує 03:45.", repeat.Caller.Message);
        Assert.Null(repeat.Caller.Sound);
        Assert.Equal("03:45", room.Room1.ClockTime);
        Assert.Equal(2, room.CurrentRoomIndex);
    }
}
