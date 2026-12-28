using OperationMidnight.Api.Models;
using OperationMidnight.Api.Puzzles;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>R3_SET_COORDINATES: нормалізація коду радара (§6), гейт живлення,
/// інфо-гілка після вирішення та її пріоритет над гейтом (ActionContract.md §5).</summary>
public partial class Room3PuzzleHandlerTests
{
    [Theory]
    [InlineData("NP-90-24")]
    [InlineData("np9024")]
    [InlineData("NP 90 24")]
    [InlineData("np-90-24")]
    public void SetCoordinates_ValidFormats_SolvesRoute(string code)
    {
        var room = PoweredRoom();

        var result = Act(room, Coordinates, PlayerRole.Player1, $"{{\"code\":\"{code}\"}}");

        Assert.True(result.Caller.Success);
        Assert.Equal("success", result.Caller.Sound);
        Assert.Equal("Маршрут прокладено: NP-90-24!", result.Caller.Message);
        Assert.Equal("NP9024", room.Room3.EnteredCoordinates);
        Assert.True(room.Room3.IsCoordinatesSolved);
        Assert.Null(result.Partner);
    }

    [Fact]
    public void SetCoordinates_NoPower_NavigatorNotResponding()
    {
        var room = NewRoom(); // живлення не в нормі

        var result = Act(room, Coordinates, PlayerRole.Player1, "{\"code\":\"NP-90-24\"}");

        Assert.False(result.Caller.Success);
        Assert.Equal("Навігатор не реагує: немає живлення.", result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Equal("", room.Room3.EnteredCoordinates);
        Assert.False(room.Room3.IsCoordinatesSolved);
    }

    [Theory]
    [InlineData("{\"code\":\"\"}")]
    [InlineData("{\"code\":\"   \"}")]
    public void SetCoordinates_EmptyCode_AsksForCode(string payloadJson)
    {
        var room = PoweredRoom(); // навіть з живленням

        var result = Act(room, Coordinates, PlayerRole.Player1, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal("Введіть код маршруту.", result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Equal("", room.Room3.EnteredCoordinates);
    }

    [Fact]
    public void SetCoordinates_WrongCode_ErrorButEnteredCoordinatesUpdated()
    {
        var room = PoweredRoom();

        var result = Act(room, Coordinates, PlayerRole.Player1, "{\"code\":\"NP-90-25\"}");

        Assert.False(result.Caller.Success);
        Assert.Equal("Маршрут не знайдено.", result.Caller.Message);
        Assert.Equal("error", result.Caller.Sound);
        Assert.Equal("NP9025", room.Room3.EnteredCoordinates); // нормалізований ввід збережено
        Assert.False(room.Room3.IsCoordinatesSolved);
    }

    [Fact]
    public void SetCoordinates_CustomRoomCode_SolvesWithDynamicMessage()
    {
        // Код маршруту — випадковий на кожну гру (§6): кімната з власним кодом
        // вирішується саме ним; текст — з кодом кімнати.
        var room = PoweredRoom();
        room.Room3.CoordinatesCode = "AB-12-34";

        var result = Act(room, Coordinates, PlayerRole.Player1, "{\"code\":\"ab-12-34\"}");

        Assert.True(result.Caller.Success);
        Assert.Equal("Маршрут прокладено: AB-12-34!", result.Caller.Message);
        Assert.Equal("AB1234", room.Room3.EnteredCoordinates);
        Assert.True(room.Room3.IsCoordinatesSolved);
    }

    [Fact]
    public void SetCoordinates_EmptyRoomCode_DefensiveNoMatch()
    {
        // Захисна гілка хендлера: порожній код кімнати (неможливий у реальній
        // грі — його ставиться фабрика CreateRoom3State) → жоден ввід не
        // збігається, лише «Маршрут не знайдено.».
        var room = PoweredRoom();
        room.Room3.CoordinatesCode = "";

        var result = Act(room, Coordinates, PlayerRole.Player1, "{\"code\":\"NP-90-24\"}");

        Assert.False(result.Caller.Success);
        Assert.Equal("Маршрут не знайдено.", result.Caller.Message);
        Assert.Equal("NP9024", room.Room3.EnteredCoordinates);
        Assert.False(room.Room3.IsCoordinatesSolved);
    }

    [Fact]
    public void SetCoordinates_AfterSolved_InfoWithoutChanges()
    {
        var room = ReadyRoom();

        var result = Act(room, Coordinates, PlayerRole.Player1, "{\"code\":\"NP-90-24\"}");

        Assert.True(result.Caller.Success);
        Assert.Equal("Маршрут уже прокладено.", result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Equal("NP9024", room.Room3.EnteredCoordinates);
    }

    [Fact]
    public void SetCoordinates_SolvedInfoPrecedesPowerGate()
    {
        // Порядок рядків контракту §5: інфо «уже прокладено» — ПЕРЕД гейтом
        // живлення (маршрут міг бути прокладено до того, як P2 щось перемкнув).
        var room = ReadyRoom();
        room.Room3.GeneratorSwitches[0] = false;
        GameRules.RecalculatePower(room.Room3);
        Assert.False(room.Room3.IsPowerBalanced);

        var result = Act(room, Coordinates, PlayerRole.Player1, "{\"code\":\"NP-90-24\"}");

        Assert.True(result.Caller.Success);
        Assert.Equal("Маршрут уже прокладено.", result.Caller.Message);
        Assert.Null(result.Caller.Sound);
    }

    [Theory]
    [InlineData("{\"code\":123}")]
    [InlineData("{\"code\":null}")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void SetCoordinates_InvalidCode_ReturnsInvalidData(string payloadJson)
    {
        var room = PoweredRoom();

        var result = Act(room, Coordinates, PlayerRole.Player1, payloadJson);

        Assert.False(result.Caller.Success);
        Assert.Equal(InvalidData, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
    }
}
