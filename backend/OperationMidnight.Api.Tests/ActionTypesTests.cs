using OperationMidnight.Api.Puzzles;

namespace OperationMidnight.Api.Tests;

/// <summary>
/// Реєстр дій (ActionContract.md §1.2, §5). Назви дій у тестах — рядкові
/// літерали (символ у символ з контрактом), а не константи <see cref="ActionTypes"/>,
/// щоб тести незалежно перевіряли значення реєстру.
/// </summary>
public class ActionTypesTests
{
    [Theory]
    [InlineData("R1_PRESS_GARLAND_COLOR")]
    [InlineData("R1_RESET_GARLAND")]
    [InlineData("R1_TUNE_RADIO")]
    [InlineData("R1_SET_CLOCK")]
    [InlineData("R2_PACK_GIFT")]
    [InlineData("R2_SEND_TUBE")]
    [InlineData("R2_OPEN_PACKAGE")]
    [InlineData("R2_UNLOCK_GARAGE")]
    [InlineData("R3_TOGGLE_SWITCH")]
    [InlineData("R3_SET_COORDINATES")]
    [InlineData("R3_PRESS_LAUNCH")]
    public void IsKnown_ReturnsTrueForAllContractActions(string actionType) =>
        Assert.True(ActionTypes.IsKnown(actionType), $"'{actionType}' має бути відомою.");

    [Theory]
    [InlineData("XXX")]
    [InlineData("")]
    [InlineData("R1_UNKNOWN")]
    [InlineData("r1_tune_radio")] // порівняння чутливе до регістру
    public void IsKnown_ReturnsFalseForUnknownAction(string actionType) =>
        Assert.False(ActionTypes.IsKnown(actionType));

    [Theory]
    // Дії Кімнати 1: для кімнати 1 — true, для 2 і 3 — false
    [InlineData("R1_PRESS_GARLAND_COLOR", 1, true)]
    [InlineData("R1_PRESS_GARLAND_COLOR", 2, false)]
    [InlineData("R1_PRESS_GARLAND_COLOR", 3, false)]
    [InlineData("R1_RESET_GARLAND", 1, true)]
    [InlineData("R1_TUNE_RADIO", 1, true)]
    [InlineData("R1_TUNE_RADIO", 2, false)]
    [InlineData("R1_SET_CLOCK", 1, true)]
    [InlineData("R1_SET_CLOCK", 3, false)]
    // Дії Кімнати 2: для кімнати 2 — true, для 1 і 3 — false
    [InlineData("R2_PACK_GIFT", 2, true)]
    [InlineData("R2_PACK_GIFT", 1, false)]
    [InlineData("R2_PACK_GIFT", 3, false)]
    [InlineData("R2_SEND_TUBE", 2, true)]
    [InlineData("R2_OPEN_PACKAGE", 2, true)]
    [InlineData("R2_UNLOCK_GARAGE", 2, true)]
    // Дії Кімнати 3: для кімнати 3 — true, для 1 і 2 — false
    [InlineData("R3_TOGGLE_SWITCH", 3, true)]
    [InlineData("R3_TOGGLE_SWITCH", 1, false)]
    [InlineData("R3_TOGGLE_SWITCH", 2, false)]
    [InlineData("R3_SET_COORDINATES", 3, true)]
    [InlineData("R3_PRESS_LAUNCH", 3, true)]
    // roomIndex поза 1..3 та невідома дія
    [InlineData("R1_SET_CLOCK", 0, false)]
    [InlineData("R1_SET_CLOCK", 4, false)]
    [InlineData("XXX", 1, false)]
    public void IsActionOfRoom_MatchesContractTables(string actionType, int roomIndex, bool expected) =>
        Assert.Equal(expected, ActionTypes.IsActionOfRoom(roomIndex, actionType));

    [Theory]
    [InlineData("R1_PRESS_GARLAND_COLOR")]
    [InlineData("R1_RESET_GARLAND")]
    [InlineData("R1_TUNE_RADIO")]
    [InlineData("R1_SET_CLOCK")]
    [InlineData("R2_PACK_GIFT")]
    [InlineData("R2_SEND_TUBE")]
    [InlineData("R2_OPEN_PACKAGE")]
    [InlineData("R2_UNLOCK_GARAGE")]
    [InlineData("R3_TOGGLE_SWITCH")]
    [InlineData("R3_SET_COORDINATES")]
    [InlineData("R3_PRESS_LAUNCH")]
    public void EveryKnownActionBelongsToExactlyOneRoom(string actionType)
    {
        var rooms = new[] { 1, 2, 3 }.Count(room => ActionTypes.IsActionOfRoom(room, actionType));

        Assert.Equal(1, rooms);
    }
}
