using System.Globalization;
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
        var reference = state.GarlandReference;

        if (count < reference.Count)
        {
            return new PuzzleResult(
                new ActionFeedbackDto(true, $"Лампочка засвітилася ({count}/{reference.Count}).", "click"));
        }

        if (state.GarlandSequence.SequenceEqual(reference, StringComparer.Ordinal))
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
            return Info($"Куранти пробили {state.ClockTarget}.");
        }

        state.RadioFrequency = frequency;

        // Цільова частота — випадкова на кожну гру (§6); сервер тримає її
        // завжди. Захисна гілка: пуста ціль (неможлива в реальній кімнаті —
        // її ставиться фабрика CreateRoom1State) → жоден збіг, лише шум.
        var target = state.RadioTargetFrequency;
        if (target is { } t && Math.Abs(frequency - t) < GameRules.RadioHitTolerance)
        {
            state.IsRadioSolved = true;
            room.AddSharedNote(GameRules.RadioSolvedNote(t, state.ClockTarget));
            return new PuzzleResult(
                new ActionFeedbackDto(
                    true,
                    $"Частота {t.ToString("0.0", CultureInfo.InvariantCulture)} FM! "
                        + $"Куранти пробили {state.ClockTarget}.",
                    "success"));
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
            return Info($"Годинник уже показує {state.ClockTarget}.");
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

        // Цільовий час — випадковий на кожну гру (§6): порівняння у форматі
        // «HH:mm» (hour/minute вже відвалідовані 0..23 / 0..59).
        if (string.Equals(state.ClockTime, state.ClockTarget, StringComparison.Ordinal))
        {
            state.IsClockSolved = true;
            room.CurrentRoomIndex = 2; // перехід у Кімнату 2; стан кімнат не скидуємо
            return new PuzzleResult(
                new ActionFeedbackDto(
                    true,
                    $"Годинник пробив {state.ClockTarget}! Двері до майстерні відчинено.",
                    "success"));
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
