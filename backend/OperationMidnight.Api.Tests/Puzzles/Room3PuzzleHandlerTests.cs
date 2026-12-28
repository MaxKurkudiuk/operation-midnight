using System.Text.Json;
using Microsoft.Extensions.Options;
using OperationMidnight.Api.Models;
using OperationMidnight.Api.Puzzles;
using OperationMidnight.Api.Services;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>
/// Хендлер Кімнати 3 (ActionContract.md §5): тумблери генератора P2, код
/// маршруту P1, синхронний «ПУСК» обох ролей. Тексти фідбеку — символьно з
/// таблиць контракту; назви дій — рядкові літерали (як в <c>ActionTypesTests</c>
/// — незалежність від реєстру). Час «ПУСК» — FakeTimeProvider (частина
/// <c>.Launch</c>). Файл розділено на частини за областями (AGENTS.md,
/// компакність): <c>.Coordinates</c>, <c>.Launch</c>, <c>.Roles</c>.
/// </summary>
public partial class Room3PuzzleHandlerTests
{
    private const string Toggle = "R3_TOGGLE_SWITCH";
    private const string Coordinates = "R3_SET_COORDINATES";
    private const string Launch = "R3_PRESS_LAUNCH";

    private const string RoleError = "Ця дія недоступна для вашої ролі.";
    private const string InvalidData = "Некоректні дані дії.";
    private const string UnknownAction = "Невідома дія.";
    private const string WrongRoomAction = "Ця дія зараз недоступна.";

    /// <summary>Код маршруту тестової кімнати (формат «XX-NN-NN», §6).</summary>
    private const string RouteCode = "NP-90-24";

    // Для дій без часу (тумблери, координати, ролі) достатньо системного
    // провайдера; «ПУСК» створює власний хендлер із FakeTimeProvider.
    private static readonly Room3PuzzleHandler Handler =
        new(Options.Create(new GameOptions()), TimeProvider.System);

    private static GameRoom NewRoom()
    {
        var started = new DateTime(2026, 12, 26, 17, 0, 0, DateTimeKind.Utc);
        return new GameRoom
        {
            RoomCode = "TEST",
            Status = GameStatus.InProgress,
            StartedAtUtc = started,
            EndsAtUtc = started.AddMinutes(30),
            // Код маршруту — випадковий на кожну гру (§6); у тестах фіксований.
            Room3 = new Room3State { CoordinatesCode = RouteCode },
        };
    }

    /// <summary>Живлення в нормі (тумблери 0, 1, 3 → 70 °C / 230 V), маршрут ще не прокладено.</summary>
    private static GameRoom PoweredRoom()
    {
        var room = NewRoom();
        foreach (var i in new[] { 0, 1, 3 })
        {
            room.Room3.GeneratorSwitches[i] = true;
        }

        GameRules.RecalculatePower(room.Room3);
        return room;
    }

    /// <summary>Кімната, готова до ПУСК: живлення в нормі + маршрут прокладено.</summary>
    private static GameRoom ReadyRoom()
    {
        var room = PoweredRoom();
        room.Room3.EnteredCoordinates = RouteCode.Replace("-", ""); // нормалізований ввід
        room.Room3.IsCoordinatesSolved = true;
        return room;
    }

    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement;

    private static PuzzleResult Act(GameRoom room, string actionType, PlayerRole role, string payloadJson = "{}") =>
        Handler.Handle(room, role, actionType, Json(payloadJson));

    // --- Тумблери (R3_TOGGLE_SWITCH, P2) ---

    [Theory]
    [InlineData(0, 55, 170)] // 20+35 / 110+60
    [InlineData(1, 45, 150)] // 20+25 / 110+40
    [InlineData(2, 35, 140)] // 20+15 / 110+30
    [InlineData(3, 10, 130)] // 20−10 / 110+20
    public void ToggleSwitch_EachSwitchAlone_ClickFeedback(int index, int temp, int voltage)
    {
        var room = NewRoom();

        var result = Act(room, Toggle, PlayerRole.Player2, $"{{\"index\":{index}}}");

        Assert.True(result.Caller.Success);
        Assert.Equal("click", result.Caller.Sound);
        Assert.Equal($"Тумблер {index + 1} перемкнуто.", result.Caller.Message);
        Assert.True(room.Room3.GeneratorSwitches[index]);
        Assert.Equal(temp, room.Room3.EngineTemp);
        Assert.Equal(voltage, room.Room3.EngineVoltage);
        Assert.False(room.Room3.IsPowerBalanced);
        Assert.Null(result.Partner);
    }

    [Fact]
    public void ToggleSwitch_CorrectCombination_OnlyLastToggleGivesSuccess()
    {
        var room = NewRoom();

        var first = Act(room, Toggle, PlayerRole.Player2, "{\"index\":0}");
        Assert.True(first.Caller.Success);
        Assert.Equal("click", first.Caller.Sound);
        Assert.Equal("Тумблер 1 перемкнуто.", first.Caller.Message);

        // 80 °C (в зоні) / 210 V (мало) — ще не баланс.
        var second = Act(room, Toggle, PlayerRole.Player2, "{\"index\":1}");
        Assert.Equal("Тумблер 2 перемкнуто.", second.Caller.Message);
        Assert.Equal(80, room.Room3.EngineTemp);
        Assert.Equal(210, room.Room3.EngineVoltage);
        Assert.False(room.Room3.IsPowerBalanced);

        // 70 °C / 230 V — єдина валідна комбінація 0, 1, 3.
        var last = Act(room, Toggle, PlayerRole.Player2, "{\"index\":3}");
        Assert.True(last.Caller.Success);
        Assert.Equal("success", last.Caller.Sound);
        Assert.Equal("Живлення в нормі! На радарі з'явився маршрут.", last.Caller.Message);
        Assert.True(room.Room3.IsPowerBalanced);
        Assert.Equal(70, room.Room3.EngineTemp);
        Assert.Equal(230, room.Room3.EngineVoltage);
    }

    [Fact]
    public void ToggleSwitch_TurningNeededSwitchOff_BalancedBecomesFalse()
    {
        var room = ReadyRoom();
        Assert.True(room.Room3.IsPowerBalanced);

        var result = Act(room, Toggle, PlayerRole.Player2, "{\"index\":0}");

        Assert.True(result.Caller.Success);
        Assert.Equal("click", result.Caller.Sound);
        Assert.Equal("Тумблер 1 перемкнуто.", result.Caller.Message);
        Assert.False(room.Room3.IsPowerBalanced);
        Assert.Equal(35, room.Room3.EngineTemp); // 70 − 35
        Assert.Equal(170, room.Room3.EngineVoltage); // 230 − 60
    }

    [Theory]
    [InlineData("{\"index\":-1}")]
    [InlineData("{\"index\":4}")]
    [InlineData("{\"index\":3.5}")]
    [InlineData("{\"index\":\"1\"}")]
    [InlineData("{\"index\":null}")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("\"1\"")]
    [InlineData("null")]
    public void ToggleSwitch_InvalidIndex_ReturnsInvalidData(string payloadJson)
    {
        var room = NewRoom();

        var result = Act(room, Toggle, PlayerRole.Player2, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal(InvalidData, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.All(room.Room3.GeneratorSwitches, s => Assert.False(s));
        Assert.Equal(20, room.Room3.EngineTemp);
        Assert.Equal(110, room.Room3.EngineVoltage);
    }
}
