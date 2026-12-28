using OperationMidnight.Api.Models;
using OperationMidnight.Api.Puzzles;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>
/// Константи, фабрики станів та перерахунок живлення Кімнати 3
/// (ActionContract.md §5/§6): матриця всіх 16 комбінацій тумблерів, внески з
/// таблиці §5, «зелена зона» (межі включно), унікальність розв'язку для
/// КОЖНОГО варіанта межі, перерахунок З нуля та формати випадкових значень.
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

    // --- Матриця всіх 16 комбінацій за дефолтними (класичними) межами ---

    [Fact]
    public void RecalculatePower_DefaultBounds_OnlySwitches013Balanced()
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
        Assert.Equal(mask == 0b1011, state.IsPowerBalanced); // за дефолтними межами валідна лише 0, 1, 3
    }

    // --- Унікальність розв'язку для кожного варіанта межі (§6) ---

    [Fact]
    public void PowerVariants_EachVariant_UniqueBalancedCombinationAmong16()
    {
        foreach (var variant in PowerVariants.All)
        {
            var balancedMasks = new List<int>();

            for (var mask = 0; mask < 16; mask++)
            {
                var state = StateWithMask(mask);
                state.PowerTempMin = variant.TempMin;
                state.PowerTempMax = variant.TempMax;
                state.PowerVoltageMin = variant.VoltageMin;
                state.PowerVoltageMax = variant.VoltageMax;

                GameRules.RecalculatePower(state);

                if (state.IsPowerBalanced)
                {
                    balancedMasks.Add(mask);
                }
            }

            Assert.Equal(new[] { variant.SwitchMask }, balancedMasks);
        }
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

    // --- Фабрики: формати випадкових значень (§6) ---

    [Fact]
    public void CreateRoom1State_RandomGarlandReferenceAndRadioTarget()
    {
        var state = GameRules.CreateRoom1State();

        Assert.Equal(GameRules.GarlandLength, state.GarlandReference.Count);
        Assert.All(state.GarlandReference, color => Assert.Contains(color, GameRules.GarlandColors));

        var target = state.RadioTargetFrequency!.Value;
        Assert.InRange(target, 88.5, 100.0); // сітка 0.5, старт 88.0 виключено
        Assert.Equal(0.0, target % 0.5, 10); // крок сітки 0.5

        // Час курантів (§6): «HH:mm», година 0..23, хвилина з чвертей.
        Assert.Matches("^[0-9]{2}:[0-9]{2}$", state.ClockTarget!);
        var parts = state.ClockTarget!.Split(':');
        Assert.InRange(int.Parse(parts[0]), 0, 23);
        Assert.Contains(int.Parse(parts[1]), new[] { 0, 15, 30, 45 });
    }

    [Fact]
    public void CreateRoom2State_RandomGarageCodeAndListCopies()
    {
        var state = GameRules.CreateRoom2State();

        Assert.Matches("^[0-9]{4}$", state.GarageCode ?? "");
        Assert.InRange(int.Parse(state.GarageCode!), 1000, 9999);
        Assert.NotSame(GameRules.GiftOrders, state.GiftOrders);
        Assert.NotSame(GameRules.LetterArchive, state.LetterArchive);
        Assert.Equal(GameRules.GiftOrders, state.GiftOrders);
        Assert.Equal(GameRules.LetterArchive, state.LetterArchive);
    }

    [Fact]
    public void CreateRoom3State_RandomVariantBoundsAndCoordinatesCode()
    {
        var state = GameRules.CreateRoom3State();

        Assert.Matches("^[A-Z]{2}-[0-9]{2}-[0-9]{2}$", state.CoordinatesCode);
        Assert.Contains(
            (state.PowerTempMin, state.PowerTempMax, state.PowerVoltageMin, state.PowerVoltageMax),
            PowerVariants.All.Select(v => (v.TempMin, v.TempMax, v.VoltageMin, v.VoltageMax)));
    }

    [Fact]
    public void Factories_RandomValues_VaryBetweenGames()
    {
        // 30 послідовних «ігор»: ймовірність, що усі значення збіглися,
        // мізерна — перевіряємо сам факт рандомізації на кожну гру.
        var garlands = new HashSet<string>();
        var radioTargets = new HashSet<double>();
        var clockTargets = new HashSet<string>();
        var garageCodes = new HashSet<string>();
        var routeCodes = new HashSet<string>();

        for (var i = 0; i < 30; i++)
        {
            var room1 = GameRules.CreateRoom1State();
            garlands.Add(string.Join(",", room1.GarlandReference));
            radioTargets.Add(room1.RadioTargetFrequency!.Value);
            clockTargets.Add(room1.ClockTarget!);
            garageCodes.Add(GameRules.CreateRoom2State().GarageCode!);
            routeCodes.Add(GameRules.CreateRoom3State().CoordinatesCode);
        }

        Assert.True(garlands.Count > 1);
        Assert.True(radioTargets.Count > 1);
        Assert.True(clockTargets.Count > 1);
        Assert.True(garageCodes.Count > 1);
        Assert.True(routeCodes.Count > 1);
    }
}
