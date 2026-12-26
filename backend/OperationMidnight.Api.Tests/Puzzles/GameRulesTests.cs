using OperationMidnight.Api.Models;
using OperationMidnight.Api.Puzzles;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>
/// Константи та перерахунок живлення Кімнати 3 (ActionContract.md §5/§6):
/// матриця всіх 16 комбінацій тумблерів, внески з таблиці §5, зелёна зона
/// (межі включно), перерахунок З нуля та нормалізований код координат.
/// </summary>
public class GameRulesTests
{
    /// <summary>Стан із увімкненими тумблерами за бітовою маскою (біт i — тумблер i).</summary>
    private static Room3State StateWithMask(int mask)
    {
        var state = new Room3State();
        for (var i = 0; i < state.GeneratorSwitches.Length; i++)
        {
            state.GeneratorSwitches[i] = (mask & (1 << i)) != 0;
        }

        return state;
    }

    // --- Матриця всіх 16 комбінацій (§5: єдина валідна — 0, 1, 3) ---

    [Fact]
    public void RecalculatePower_All16Combinations_OnlySwitches013Balanced()
    {
        var balancedCount = 0;

        for (var mask = 0; mask < 16; mask++)
        {
            var state = StateWithMask(mask);

            GameRules.RecalculatePower(state);

            var isTargetCombination = mask == 0b1011; // тумблери 1, 2, 4 (індекси 0, 1, 3)
            Assert.Equal(isTargetCombination, state.IsPowerBalanced);
            if (isTargetCombination)
            {
                Assert.Equal(70, state.EngineTemp);
                Assert.Equal(230, state.EngineVoltage);
                balancedCount++;
            }
        }

        Assert.Equal(1, balancedCount);
    }

    [Theory]
    [InlineData(0, 20, 110)] // усі вимкнено — база
    [InlineData(0b1111, 85, 260)] // усі увімкнено
    [InlineData(0b0111, 95, 240)] // 1+2+3: напруга в зоні, але перегрів (95 > 80)
    [InlineData(0b0011, 80, 210)] // 1+2: температура на межі (80 ∈ зоні), напруги мало (210 < 220)
    [InlineData(0b1101, 60, 220)] // 0+2+3: напруга на межі (220 ∈ зоні), температури мало (60 < 70)
    public void RecalculatePower_ControlExamples_ExpectedReadings(int mask, int expectedTemp, int expectedVoltage)
    {
        var state = StateWithMask(mask);

        GameRules.RecalculatePower(state);

        Assert.Equal(expectedTemp, state.EngineTemp);
        Assert.Equal(expectedVoltage, state.EngineVoltage);
        Assert.Equal(mask == 0b1011, state.IsPowerBalanced); // валідна лише комбінація 0, 1, 3
    }

    // --- Внески та база символьно з таблиці §5 ---

    [Fact]
    public void SwitchDeltas_AndBase_MatchContractTable()
    {
        Assert.Equal(new[] { 35, 25, 15, -10 }, GameRules.SwitchTempDeltas);
        Assert.Equal(new[] { 60, 40, 30, 20 }, GameRules.SwitchVoltageDeltas);
        Assert.Equal(20, GameRules.BaseEngineTemp);
        Assert.Equal(110, GameRules.BaseEngineVoltage);
    }

    // --- Перерахунок З нуля (§5: значення не накопичуються) ---

    [Fact]
    public void RecalculatePower_RepeatedCall_ResultsAreIdentical()
    {
        var state = StateWithMask(0b1011);

        GameRules.RecalculatePower(state);
        GameRules.RecalculatePower(state);
        GameRules.RecalculatePower(state);

        Assert.Equal(70, state.EngineTemp);
        Assert.Equal(230, state.EngineVoltage);
        Assert.True(state.IsPowerBalanced);
    }

    [Fact]
    public void RecalculatePower_TurningSwitchOff_LowersReadings()
    {
        var state = StateWithMask(0b1011);
        GameRules.RecalculatePower(state);
        Assert.True(state.IsPowerBalanced);

        state.GeneratorSwitches[0] = false; // вимкнути тумблер 1 (−35 °C, −60 V)
        GameRules.RecalculatePower(state);

        Assert.Equal(35, state.EngineTemp);
        Assert.Equal(170, state.EngineVoltage);
        Assert.False(state.IsPowerBalanced);
    }

    // --- Код координат (§6: нормалізована форма для порівняння) ---

    [Fact]
    public void CoordinatesCode_NormalizedForm()
    {
        Assert.Equal("NP9024", GameRules.CoordinatesCode);
    }
}
