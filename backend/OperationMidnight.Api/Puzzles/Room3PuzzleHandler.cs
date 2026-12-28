using System.Text.Json;
using Microsoft.Extensions.Options;
using OperationMidnight.Api.Models;
using OperationMidnight.Api.Services;

namespace OperationMidnight.Api.Puzzles;

/// <summary>
/// Загадки Кімнати 3 «Диспетчерська санчат» (ActionContract.md §5):
/// балансування генератора (P2) → код маршруту з радара (P1) → синхронний
/// «ПУСК» (обидві ролі; вікно — <see cref="GameOptions.LaunchWindowSeconds"/>).
/// Чистий синхронний хендлер: змінює лише <see cref="GameRoom"/> і повертає
/// <see cref="PuzzleResult"/> — без IHubContext, без await; фідбек партнеру
/// (перше натискання ПУСК / розсинхрон) повертається через
/// <see cref="PuzzleResult.Partner"/> — розсилку робить GameHub (§1.2.5).
/// </summary>
public sealed class Room3PuzzleHandler(
    IOptions<GameOptions> options,
    TimeProvider timeProvider) : IPuzzleHandler
{
    // Дзеркало опцій протоколу хабу: ключі payload у контракті — у нижньому
    // регістрі (index/code), порівняння імен без урахування регістру.
    private static readonly JsonSerializerOptions DeserializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly double _launchWindowSeconds = options.Value.LaunchWindowSeconds;
    private readonly TimeProvider _timeProvider = timeProvider;

    /// <inheritdoc/>
    public int RoomIndex => 3;

    /// <inheritdoc/>
    public PuzzleResult Handle(GameRoom room, PlayerRole role, string actionType, JsonElement payload) =>
        actionType switch
        {
            ActionTypes.ToggleSwitch => ToggleSwitch(room, role, payload),
            ActionTypes.SetCoordinates => SetCoordinates(room, role, payload),
            ActionTypes.PressLaunch => PressLaunch(room, role, payload),
            // У грі цю гілку відсікає хаб (контракт §1.2); потрібна для прямих тестів.
            _ => UnknownAction(actionType),
        };

    // --- R3_TOGGLE_SWITCH (P2): інвертує тумблер і перераховує живлення ---

    private static PuzzleResult ToggleSwitch(GameRoom room, PlayerRole role, JsonElement payload)
    {
        if (role != PlayerRole.Player2)
        {
            return RoleMismatch();
        }

        var request = Deserialize<ToggleSwitchRequest>(payload);
        if (request?.Index is not { } index || index is < 0 or > 3)
        {
            return Fail("Некоректні дані дії.");
        }

        var state = room.Room3;
        state.GeneratorSwitches[index] = !state.GeneratorSwitches[index];
        GameRules.RecalculatePower(state);

        return state.IsPowerBalanced
            ? new PuzzleResult(new ActionFeedbackDto(
                true, "Живлення в нормі! На радарі з'явився маршрут.", "success"))
            : new PuzzleResult(new ActionFeedbackDto(
                true, $"Тумблер {index + 1} перемкнуто.", "click"));
    }

    // --- R3_SET_COORDINATES (P1): код маршруту з радара ---

    private static PuzzleResult SetCoordinates(GameRoom room, PlayerRole role, JsonElement payload)
    {
        if (role != PlayerRole.Player1)
        {
            return RoleMismatch();
        }

        var request = Deserialize<SetCoordinatesRequest>(payload);
        if (request?.Code is not { } code)
        {
            return Fail("Некоректні дані дії.");
        }

        var state = room.Room3;

        // Порядок рядків контракту §5: інфо про вирішене передує гейту живлення.
        if (state.IsCoordinatesSolved)
        {
            return Info("Маршрут уже прокладено.");
        }

        // Гейт: код диктує радар, а радар — лише за стабільного живлення.
        if (!state.IsPowerBalanced)
        {
            return new PuzzleResult(new ActionFeedbackDto(false, "Навігатор не реагує: немає живлення."));
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            return Fail("Введіть код маршруту.");
        }

        state.EnteredCoordinates = NormalizeCode(code);

        // Код маршруту — випадковий на кожну гру (§6); порівняння після
        // нормалізації обох сторін. Порожній код кімнати (захисна гілка —
        // реальна кімната завжди має код від фабрики CreateRoom3State) →
        // жоден ввід не збігається.
        var roomCode = state.CoordinatesCode;
        if (!string.IsNullOrWhiteSpace(roomCode)
            && string.Equals(state.EnteredCoordinates, NormalizeCode(roomCode), StringComparison.Ordinal))
        {
            state.IsCoordinatesSolved = true;
            return new PuzzleResult(new ActionFeedbackDto(true, $"Маршрут прокладено: {roomCode}!", "success"));
        }

        return new PuzzleResult(new ActionFeedbackDto(false, "Маршрут не знайдено.", "error"));
    }

    /// <summary>Нормалізація коду (§6): верхній регістр, без пробілів і дефісів.</summary>
    private static string NormalizeCode(string code) =>
        code.Replace(" ", string.Empty).Replace("-", string.Empty).ToUpperInvariant();

    // --- R3_PRESS_LAUNCH (обидві ролі; детально §5, п. 1–3) ---

    private PuzzleResult PressLaunch(GameRoom room, PlayerRole role, JsonElement payload)
    {
        // Тиснути можуть обидві ролі; будь-яка інша — та сама mismatch-
        // відповідь (захисно: хаб ролі поза Player1/Player2 не пропускає).
        if (role is not (PlayerRole.Player1 or PlayerRole.Player2))
        {
            return RoleMismatch();
        }

        if (payload.ValueKind != JsonValueKind.Object)
        {
            return Fail("Некоректні дані дії.");
        }

        var state = room.Room3;

        // Гейти: обидва — false, sound null, стан без змін (§5, п. 1–2).
        if (!state.IsPowerBalanced)
        {
            return new PuzzleResult(new ActionFeedbackDto(false, "Пуск заблоковано: живлення не в нормі."));
        }

        if (!state.IsCoordinatesSolved)
        {
            return new PuzzleResult(new ActionFeedbackDto(false, "Пуск заблоковано: маршрут не прокладено."));
        }

        // Час ініціатора ЗАВЖДИ перезаписується (§5, п. 3).
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (role == PlayerRole.Player1)
        {
            state.Player1LaunchAtUtc = now;
        }
        else
        {
            state.Player2LaunchAtUtc = now;
        }

        var partner = role == PlayerRole.Player1 ? state.Player2LaunchAtUtc : state.Player1LaunchAtUtc;

        if (partner is null)
        {
            return new PuzzleResult(
                new ActionFeedbackDto(true, "ПУСК активовано. Чекаємо на партнера…", "launch"),
                new ActionFeedbackDto(true, "Партнер натиснув ПУСК! Тисни зараз!", "launch"));
        }

        if (Math.Abs((now - partner.Value).TotalSeconds) <= _launchWindowSeconds)
        {
            room.Status = GameStatus.Won;
            room.FinishedAtUtc = now; // час заморожується (§4)
            return new PuzzleResult(
                new ActionFeedbackDto(true, "Синхронізація! Санчата злітають!", "victory"));
        }

        // Різниця більша за вікно: обидва натискання скидаються; обидва
        // отримують той самий фідбек (партнеру — подією ActionFeedback).
        state.Player1LaunchAtUtc = null;
        state.Player2LaunchAtUtc = null;
        return new PuzzleResult(
            new ActionFeedbackDto(false, "Розсинхронізація! Натисніть ПУСК одночасно.", "error"),
            new ActionFeedbackDto(false, "Розсинхронізація! Натисніть ПУСК одночасно.", "error"));
    }

    // --- Payload-рекорди дій (контракт §5; ключі — у нижньому регістрі) ---

    private sealed record ToggleSwitchRequest(int? Index);

    private sealed record SetCoordinatesRequest(string? Code);

    // --- Допоміжні ---

    /// <summary>Дія відома, але не з цих трьох — відсіюється хабом; для прямих тестів.</summary>
    private static PuzzleResult UnknownAction(string actionType) =>
        ActionTypes.IsKnown(actionType)
            ? Fail("Ця дія зараз недоступна.")
            : Fail("Невідома дія.");

    private static PuzzleResult RoleMismatch() => Fail("Ця дія недоступна для вашої ролі.");

    private static PuzzleResult Fail(string message) => new(new ActionFeedbackDto(false, message));

    private static PuzzleResult Info(string message) => new(new ActionFeedbackDto(true, message));

    private static T? Deserialize<T>(JsonElement payload) where T : class
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(payload, DeserializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
