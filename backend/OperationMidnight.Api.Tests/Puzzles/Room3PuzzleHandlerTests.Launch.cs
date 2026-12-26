using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using OperationMidnight.Api.Models;
using OperationMidnight.Api.Puzzles;
using OperationMidnight.Api.Services;

namespace OperationMidnight.Api.Tests.Puzzles;

/// <summary>R3_PRESS_LAUNCH: гейти, перше натискання та фідбек партнеру,
/// синхронне вікно (рівно 3.0 с — перемога; 3.001 с — розсинхрон зі скиданням),
/// перезапис власного часу (ActionContract.md §5, п. 1–3). Час — FakeTimeProvider.</summary>
public partial class Room3PuzzleHandlerTests
{
    private const string LaunchWaiting = "ПУСК активовано. Чекаємо на партнера…";
    private const string PartnerPressed = "Партнер натиснув ПУСК! Тисни зараз!";
    private const string SyncVictory = "Синхронізація! Санчата злітають!";
    private const string DesyncError = "Розсинхронізація! Натисніть ПУСК одночасно.";

    private static readonly DateTime Epoch = new(2026, 12, 26, 18, 0, 0, DateTimeKind.Utc);

    /// <summary>Хендлер із керованим часом: старт — фіксована Epoch.</summary>
    private static (Room3PuzzleHandler Handler, FakeTimeProvider Time) NewTimedHandler()
    {
        var time = new FakeTimeProvider();
        time.SetUtcNow(new DateTimeOffset(Epoch, TimeSpan.Zero));
        return (new Room3PuzzleHandler(Options.Create(new GameOptions()), time), time);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("\"{}\"")]
    [InlineData("null")]
    public void PressLaunch_NonObjectPayload_ReturnsInvalidData(string payloadJson)
    {
        var (handler, _) = NewTimedHandler();
        var room = ReadyRoom();

        var result = handler.Handle(room, PlayerRole.Player1, Launch, Json(payloadJson));

        Assert.False(result.Caller.Success);
        Assert.Equal(InvalidData, result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Null(room.Room3.Player1LaunchAtUtc);
    }

    [Fact]
    public void PressLaunch_NoPower_BlockedWithoutChanges()
    {
        var (handler, _) = NewTimedHandler();
        var room = NewRoom(); // живлення не в нормі (маршрут теж не прокладено)

        var result = handler.Handle(room, PlayerRole.Player1, Launch, Json("{}"));

        Assert.False(result.Caller.Success);
        Assert.Equal("Пуск заблоковано: живлення не в нормі.", result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Null(result.Partner);
        Assert.Null(room.Room3.Player1LaunchAtUtc);
        Assert.Null(room.Room3.Player2LaunchAtUtc);
        Assert.Equal(GameStatus.InProgress, room.Status);
    }

    [Fact]
    public void PressLaunch_NoCoordinates_BlockedWithoutChanges()
    {
        var (handler, _) = NewTimedHandler();
        var room = PoweredRoom(); // живлення є, маршруту ще немає

        var result = handler.Handle(room, PlayerRole.Player1, Launch, Json("{}"));

        Assert.False(result.Caller.Success);
        Assert.Equal("Пуск заблоковано: маршрут не прокладено.", result.Caller.Message);
        Assert.Null(result.Caller.Sound);
        Assert.Null(room.Room3.Player1LaunchAtUtc);
        Assert.Equal(GameStatus.InProgress, room.Status);
    }

    [Fact]
    public void PressLaunch_P1First_WaitsAndAlertsPartner()
    {
        var (handler, _) = NewTimedHandler();
        var room = ReadyRoom();

        var result = handler.Handle(room, PlayerRole.Player1, Launch, Json("{}"));

        Assert.True(result.Caller.Success);
        Assert.Equal("launch", result.Caller.Sound);
        Assert.Equal(LaunchWaiting, result.Caller.Message);
        Assert.NotNull(result.Partner);
        Assert.True(result.Partner.Success);
        Assert.Equal("launch", result.Partner.Sound);
        Assert.Equal(PartnerPressed, result.Partner.Message);
        Assert.Equal(Epoch, room.Room3.Player1LaunchAtUtc!.Value);
        Assert.Null(room.Room3.Player2LaunchAtUtc);
        Assert.Equal(GameStatus.InProgress, room.Status);
    }

    [Fact]
    public void PressLaunch_P2First_WaitsAndAlertsPartner()
    {
        var (handler, _) = NewTimedHandler();
        var room = ReadyRoom();

        var result = handler.Handle(room, PlayerRole.Player2, Launch, Json("{}"));

        Assert.Equal(LaunchWaiting, result.Caller.Message);
        Assert.Equal(PartnerPressed, result.Partner!.Message);
        Assert.Equal(Epoch, room.Room3.Player2LaunchAtUtc!.Value);
        Assert.Null(room.Room3.Player1LaunchAtUtc);
    }

    [Fact]
    public void PressLaunch_ExactlyWindowSeconds_Won()
    {
        var (handler, time) = NewTimedHandler();
        var room = ReadyRoom();

        handler.Handle(room, PlayerRole.Player1, Launch, Json("{}"));
        time.Advance(TimeSpan.FromSeconds(3.0)); // рівно вікно — встигає (<=)
        var result = handler.Handle(room, PlayerRole.Player2, Launch, Json("{}"));

        Assert.True(result.Caller.Success);
        Assert.Equal("victory", result.Caller.Sound);
        Assert.Equal(SyncVictory, result.Caller.Message);
        Assert.Null(result.Partner); // партнер бачить StateUpdated з Won, не тост
        Assert.Equal(GameStatus.Won, room.Status);
        Assert.Equal(Epoch.AddSeconds(3.0), room.FinishedAtUtc!.Value);
    }

    [Fact]
    public void PressLaunch_SlightlyOverWindow_DesyncResetsBoth()
    {
        var (handler, time) = NewTimedHandler();
        var room = ReadyRoom();

        handler.Handle(room, PlayerRole.Player1, Launch, Json("{}"));
        time.Advance(TimeSpan.FromSeconds(3.001)); // різниця більша за вікно
        var result = handler.Handle(room, PlayerRole.Player2, Launch, Json("{}"));

        Assert.False(result.Caller.Success);
        Assert.Equal("error", result.Caller.Sound);
        Assert.Equal(DesyncError, result.Caller.Message);
        Assert.NotNull(result.Partner);
        Assert.Equal("error", result.Partner.Sound);
        Assert.Equal(DesyncError, result.Partner.Message);
        Assert.Null(room.Room3.Player1LaunchAtUtc); // обидва часи скинуто
        Assert.Null(room.Room3.Player2LaunchAtUtc);
        Assert.Equal(GameStatus.InProgress, room.Status);
    }

    [Fact]
    public void PressLaunch_SamePlayerTwice_OwnTimeOverwritten()
    {
        var (handler, time) = NewTimedHandler();
        var room = ReadyRoom();

        var first = handler.Handle(room, PlayerRole.Player1, Launch, Json("{}"));
        Assert.Equal(LaunchWaiting, first.Caller.Message);
        Assert.Equal(Epoch, room.Room3.Player1LaunchAtUtc!.Value);

        time.Advance(TimeSpan.FromSeconds(2));
        var second = handler.Handle(room, PlayerRole.Player1, Launch, Json("{}"));

        Assert.Equal(LaunchWaiting, second.Caller.Message); // партнер усе ще не тиснув
        Assert.Equal(Epoch.AddSeconds(2), room.Room3.Player1LaunchAtUtc!.Value); // час оновлено

        // Партнер тисне через 1 с від НОВОГО часу P1 — синхронізація.
        time.Advance(TimeSpan.FromSeconds(1));
        var win = handler.Handle(room, PlayerRole.Player2, Launch, Json("{}"));

        Assert.True(win.Caller.Success);
        Assert.Equal(SyncVictory, win.Caller.Message);
        Assert.Equal(GameStatus.Won, room.Status);
    }

    [Fact]
    public void PressLaunch_AfterDesync_SyncRetry_Won()
    {
        var (handler, time) = NewTimedHandler();
        var room = ReadyRoom();

        handler.Handle(room, PlayerRole.Player1, Launch, Json("{}"));
        time.Advance(TimeSpan.FromSeconds(5));
        var desync = handler.Handle(room, PlayerRole.Player2, Launch, Json("{}"));
        Assert.Equal(DesyncError, desync.Caller.Message);
        Assert.Null(room.Room3.Player1LaunchAtUtc);

        // Повторна синхронна спроба: P1 і P2 підряд.
        handler.Handle(room, PlayerRole.Player1, Launch, Json("{}"));
        var win = handler.Handle(room, PlayerRole.Player2, Launch, Json("{}"));

        Assert.True(win.Caller.Success);
        Assert.Equal(SyncVictory, win.Caller.Message);
        Assert.Equal(GameStatus.Won, room.Status);
    }
}
