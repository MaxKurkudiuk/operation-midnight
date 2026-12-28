using System.Globalization;
using System.Text.Json;
using OperationMidnight.Api.Models;
using OperationMidnight.Api.Puzzles;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>
/// Хендлер Кімнати 1 (ActionContract.md §5): ролі, payload, гейти, перехід у
/// Кімнату 2. Тексти фідбеку — символьно з таблиць контракту; назви дій —
/// рядкові літерали (як в <c>ActionTypesTests</c> — незалежність від реєстру).
/// Файл розділено на частини за областями загадок (AGENTS.md, компакність):
/// <c>.Radio</c>, <c>.Clock</c>, <c>.Roles</c>.
/// </summary>
public partial class Room1PuzzleHandlerTests
{
    private const string Press = "R1_PRESS_GARLAND_COLOR";
    private const string Reset = "R1_RESET_GARLAND";
    private const string Tune = "R1_TUNE_RADIO";
    private const string Clock = "R1_SET_CLOCK";

    private const string RoleError = "Ця дія недоступна для вашої ролі.";
    private const string InvalidData = "Некоректні дані дії.";
    private const string UnknownAction = "Невідома дія.";
    private const string WrongRoomAction = "Ця дія зараз недоступна.";

    /// <summary>Цільова частота дефолтного стану Кімнати 1 (Room1State).</summary>
    private const double DefaultRadioTarget = 98.5;

    /// <summary>Формат частоти 0.0 — інваріантний, як на сервері.</summary>
    private static string Freq(double frequency) =>
        frequency.ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>Нотатка радіо з цільовою частотою та часом кімнати (§6).</summary>
    private static string RadioNote(double frequency, string clockTime = "03:45") =>
        $"Радіо {Freq(frequency)} FM: куранти пробили {clockTime}";

    private const string RadioGate = "Спочатку знайдіть частоту в шухляді каміна.";

    private static readonly Room1PuzzleHandler Handler = new();

    private static GameRoom NewRoom() => new() { RoomCode = "TEST" };

    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement;

    private static PuzzleResult Act(GameRoom room, string actionType, PlayerRole role, string payloadJson = "{}") =>
        Handler.Handle(room, role, actionType, Json(payloadJson));

    private static GameRoom RoomWithSolvedGarland()
    {
        var room = NewRoom();
        foreach (var color in new[] { "Red", "Blue", "Yellow", "Green", "Red" })
        {
            Act(room, Press, PlayerRole.Player1, $"{{\"color\":\"{color}\"}}");
        }
        return room;
    }

    private static GameRoom RoomWithRadioSolved()
    {
        var room = NewRoom();
        room.Room1.IsRadioSolved = true;
        return room;
    }

    // --- Гірлянда ---

    [Fact]
    public void PressGarlandColor_CorrectSequence_SolvesAndOpensDrawer()
    {
        var room = NewRoom();

        for (var i = 0; i < 4; i++)
        {
            var color = new[] { "Red", "Blue", "Yellow", "Green" }[i];
            var press = Act(room, Press, PlayerRole.Player1, $"{{\"color\":\"{color}\"}}");
            Assert.True(press.Caller.Success);
            Assert.Equal("click", press.Caller.Sound);
            Assert.Equal($"Лампочка засвітилася ({i + 1}/5).", press.Caller.Message);
        }

        var fifth = Act(room, Press, PlayerRole.Player1, "{\"color\":\"Red\"}");
        Assert.True(fifth.Caller.Success);
        Assert.Equal("Гірлянда сяє! Шухляда каміна відчинилася.", fifth.Caller.Message);
        Assert.Equal("success", fifth.Caller.Sound);

        Assert.True(room.Room1.IsGarlandSolved);
        Assert.True(room.Room1.IsDrawerOpen);
        Assert.Equal(new[] { "Red", "Blue", "Yellow", "Green", "Red" }, room.Room1.GarlandSequence);
    }

    [Fact]
    public void PressGarlandColor_WrongFifthColor_ResetsSequenceWithError()
    {
        var room = NewRoom();
        foreach (var color in new[] { "Red", "Blue", "Yellow", "Green" })
        {
            Act(room, Press, PlayerRole.Player1, $"{{\"color\":\"{color}\"}}");
        }

        var fifth = Act(room, Press, PlayerRole.Player1, "{\"color\":\"Green\"}");

        Assert.False(fifth.Caller.Success);
        Assert.Equal("Гірлянда згасла, спробуйте інший порядок.", fifth.Caller.Message);
        Assert.Equal("error", fifth.Caller.Sound);
        Assert.Empty(room.Room1.GarlandSequence);
        Assert.False(room.Room1.IsGarlandSolved);
        Assert.False(room.Room1.IsDrawerOpen);
    }

    [Fact]
    public void PressGarlandColor_CustomRoomReference_SolvesWithItsSequence()
    {
        // Еталон випадковий на кожну гру (§6): кімната з власним еталоном
        // вирішується саме його послідовністю.
        var room = NewRoom();
        room.Room1.GarlandReference = ["Green", "Yellow", "Blue", "Red", "Green"];

        foreach (var color in new[] { "Green", "Yellow", "Blue", "Red", "Green" })
        {
            var press = Act(room, Press, PlayerRole.Player1, $"{{\"color\":\"{color}\"}}");
            Assert.True(press.Caller.Success);
        }

        Assert.True(room.Room1.IsGarlandSolved);
        Assert.True(room.Room1.IsDrawerOpen);
    }

    [Fact]
    public void PressGarlandColor_CustomRoomReference_WrongSequenceResets()
    {
        var room = NewRoom();
        room.Room1.GarlandReference = ["Green", "Yellow", "Blue", "Red", "Green"];
        foreach (var color in new[] { "Green", "Yellow", "Blue", "Red" })
        {
            Act(room, Press, PlayerRole.Player1, $"{{\"color\":\"{color}\"}}");
        }

        // 5-й «Red» замість еталонного «Green» — класична послідовність не
        // допомагає, еталон кімнати єдиний.
        var fifth = Act(room, Press, PlayerRole.Player1, "{\"color\":\"Red\"}");

        Assert.False(fifth.Caller.Success);
        Assert.Equal("Гірлянда згасла, спробуйте інший порядок.", fifth.Caller.Message);
        Assert.Empty(room.Room1.GarlandSequence);
    }

    [Theory]
    [InlineData("{\"color\":\"Purple\"}")]
    [InlineData("{\"color\":3}")]
    [InlineData("{\"color\":null}")]
    [InlineData("{}")]
    [InlineData("{\"colour\":\"Red\"}")]
    [InlineData("[]")]
    [InlineData("\"Red\"")]
    [InlineData("5")]
    [InlineData("null")]
    public void PressGarlandColor_InvalidPayload_ReturnsInvalidData(string payloadJson)
    {
        var room = NewRoom();

        var result = Act(room, Press, PlayerRole.Player1, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal(InvalidData, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Empty(room.Room1.GarlandSequence);
    }

    [Fact]
    public void PressGarlandColor_AfterSolved_DoesNotChangeState()
    {
        var room = RoomWithSolvedGarland();

        var press = Act(room, Press, PlayerRole.Player1, "{\"color\":\"Blue\"}");

        Assert.True(press.Caller.Success);
        Assert.Equal("Гірлянду вже запалено.", press.Caller.Message);
        Assert.Null(press.Caller.Sound);
        Assert.Equal(5, room.Room1.GarlandSequence.Count);
        Assert.True(room.Room1.IsGarlandSolved);
        Assert.True(room.Room1.IsDrawerOpen);
    }

    [Fact]
    public void ResetGarland_ClearsSequence()
    {
        var room = NewRoom();
        Act(room, Press, PlayerRole.Player1, "{\"color\":\"Red\"}");
        Act(room, Press, PlayerRole.Player1, "{\"color\":\"Blue\"}");

        var reset = Act(room, Reset, PlayerRole.Player1);

        Assert.True(reset.Caller.Success);
        Assert.Equal("Послідовність скинуто.", reset.Caller.Message);
        Assert.Equal("click", reset.Caller.Sound);
        Assert.Empty(room.Room1.GarlandSequence);
    }

    [Fact]
    public void ResetGarland_AfterSolved_InfoWithoutChanges()
    {
        var room = RoomWithSolvedGarland();

        var reset = Act(room, Reset, PlayerRole.Player1);

        Assert.True(reset.Caller.Success);
        Assert.Equal("Гірлянду вже запалено.", reset.Caller.Message);
        Assert.Null(reset.Caller.Sound);
        Assert.Equal(5, room.Room1.GarlandSequence.Count);
        Assert.True(room.Room1.IsGarlandSolved);
    }
}
