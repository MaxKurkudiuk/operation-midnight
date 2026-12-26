using System.Text.Json;
using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Puzzles;

/// <summary>
/// Загадки Кімнати 1 «Вітальня / Комора ельфів» (ActionContract.md §5):
/// кооперативний ланцюжок «Малюнок → Гірлянда → Шухляда → Радіо → Годинник».
/// Чистий синхронний хендлер: змінює лише <see cref="GameRoom"/> і повертає
/// <see cref="PuzzleResult"/> — без IHubContext, без await, без серіалізації.
/// </summary>
public sealed class Room1PuzzleHandler : IPuzzleHandler
{
    // Дзеркало опцій протоколу хабу: ключі payload у контракті — у нижньому
    // регістрі (color/frequency/hour/minute), порівняння імен без урахування
    // регістру.
    private static readonly JsonSerializerOptions DeserializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    /// <inheritdoc/>
    public int RoomIndex => 1;

    /// <inheritdoc/>
    public PuzzleResult Handle(GameRoom room, PlayerRole role, string actionType, JsonElement payload) =>
        actionType switch
        {
            ActionTypes.PressGarlandColor => PressGarlandColor(room, role, payload),
            ActionTypes.ResetGarland => ResetGarland(room, role),
            ActionTypes.TuneRadio => TuneRadio(room, role, payload),
            ActionTypes.SetClock => SetClock(room, role, payload),
            // У грі цю гілку відсікає хаб (контракт §1.2); потрібна для прямих тестів.
            _ => UnknownAction(actionType),
        };

    private static PuzzleResult PressGarlandColor(GameRoom room, PlayerRole role, JsonElement payload)
    {
        if (role != PlayerRole.Player1)
        {
            return RoleMismatch();
        }

        var request = Deserialize<PressGarlandColorRequest>(payload);
        if (request?.Color is not { } color || !GameRules.GarlandColors.Contains(color))
        {
            return Fail("Некоректні дані дії.");
        }

        var state = room.Room1;
        if (state.IsGarlandSolved)
        {
            return Info("Гірлянду вже запалено.");
        }

        state.GarlandSequence.Add(color);
        var count = state.GarlandSequence.Count;

        if (count < GameRules.GarlandReference.Count)
        {
            return new PuzzleResult(
                new ActionFeedbackDto(true, $"Лампочка засвітилася ({count}/{GameRules.GarlandReference.Count}).", "click"));
        }

        if (state.GarlandSequence.SequenceEqual(GameRules.GarlandReference, StringComparer.Ordinal))
        {
            state.IsGarlandSolved = true;
            state.IsDrawerOpen = true;
            return new PuzzleResult(
                new ActionFeedbackDto(true, "Гірлянда сяє! Шухляда каміна відчинилася.", "success"));
        }

        state.GarlandSequence.Clear();
        return new PuzzleResult(
            new ActionFeedbackDto(false, "Гірлянда згасла, спробуйте інший порядок.", "error"));
    }

    private static PuzzleResult ResetGarland(GameRoom room, PlayerRole role)
    {
        if (role != PlayerRole.Player1)
        {
            return RoleMismatch();
        }

        var state = room.Room1;
        if (state.IsGarlandSolved)
        {
            return Info("Гірлянду вже запалено.");
        }

        state.GarlandSequence.Clear();
        return new PuzzleResult(new ActionFeedbackDto(true, "Послідовність скинуто.", "click"));
    }

    private static PuzzleResult TuneRadio(GameRoom room, PlayerRole role, JsonElement payload)
    {
        if (role != PlayerRole.Player2)
        {
            return RoleMismatch();
        }

        var request = Deserialize<TuneRadioRequest>(payload);
        if (request?.Frequency is not { } element || element.ValueKind != JsonValueKind.Number)
        {
            return Fail("Некоректні дані дії.");
        }

        var frequency = element.GetDouble();
        if (frequency < GameRules.RadioMinFrequency || frequency > GameRules.RadioMaxFrequency)
        {
            return Fail("Некоректні дані дії.");
        }

        var state = room.Room1;

        // Гейт: частоту продиктовує записка в шухляді (isDrawerOpen ставиться
        // сервером разом з isGarlandSolved). Перевіряється після payload/діапазону —
        // некоректні дані відкидаються першими.
        if (!state.IsDrawerOpen)
        {
            return new PuzzleResult(new ActionFeedbackDto(false, "Спочатку знайдіть частоту в шухляді каміна."));
        }

        if (state.IsRadioSolved)
        {
            return Info("Куранти пробили 03:45.");
        }

        state.RadioFrequency = frequency;

        if (Math.Abs(frequency - GameRules.RadioTargetFrequency) < GameRules.RadioHitTolerance)
        {
            state.IsRadioSolved = true;
            room.AddSharedNote(GameRules.RadioSolvedNote);
            return new PuzzleResult(
                new ActionFeedbackDto(true, "Частота 104.5 FM! Куранти пробили 03:45.", "success"));
        }

        return new PuzzleResult(new ActionFeedbackDto(false, "Лише шум ефіру…"));
    }

    private static PuzzleResult SetClock(GameRoom room, PlayerRole role, JsonElement payload)
    {
        if (role != PlayerRole.Player1)
        {
            return RoleMismatch();
        }

        var state = room.Room1;
        if (state.IsClockSolved)
        {
            return Info("Годинник уже показує 03:45.");
        }

        if (!state.IsRadioSolved)
        {
            return new PuzzleResult(new ActionFeedbackDto(false, "Спочатку дізнайтеся час із радіо."));
        }

        var request = Deserialize<SetClockRequest>(payload);
        if (request is null
            || !TryGetInt(request.Hour, out var hour) || hour is < 0 or > 23
            || !TryGetInt(request.Minute, out var minute) || minute is < 0 or > 59)
        {
            return Fail("Некоректні дані дії.");
        }

        state.ClockTime = $"{hour:D2}:{minute:D2}";

        if (hour == GameRules.ClockHour && minute == GameRules.ClockMinute)
        {
            state.IsClockSolved = true;
            room.CurrentRoomIndex = 2; // перехід у Кімнату 2; стан кімнат не скидуємо
            return new PuzzleResult(
                new ActionFeedbackDto(true, "Годинник пробив 03:45! Двері до майстерні відчинено.", "success"));
        }

        return new PuzzleResult(
            new ActionFeedbackDto(false, "Стрілки завмерли, але нічого не сталося.", "error"));
    }

    // --- Payload-рекорди дій (контракт §5; ключі — у нижньому регістрі) ---

    private sealed record PressGarlandColorRequest(string? Color);

    private sealed record TuneRadioRequest(JsonElement? Frequency);

    private sealed record SetClockRequest(JsonElement? Hour, JsonElement? Minute);

    // --- Допоміжні ---

    /// <summary>Дія відома, але не з цих чотирьох — відсіюється хабом; для прямих тестів.</summary>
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

    private static bool TryGetInt(JsonElement? element, out int value)
    {
        value = 0;

        if (element is not { } e || e.ValueKind != JsonValueKind.Number)
        {
            return false;
        }

        return e.TryGetInt32(out value);
    }
}
