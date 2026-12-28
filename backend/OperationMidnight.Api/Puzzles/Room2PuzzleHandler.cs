using System.Text.Json;
using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Puzzles;

/// <summary>
/// Загадки Кімнати 2 «Майстерня іграшок та Конвеєр» (ActionContract.md §5):
/// кооперативний ланцюжок «Каталог листів → Пакування 3 подарунків →
/// Капсула пневмопошти → Код від гаража». Чистий синхронний хендлер:
/// змінює лише <see cref="GameRoom"/> і повертає <see cref="PuzzleResult"/> —
/// без IHubContext, без await, без серіалізації.
/// </summary>
public sealed class Room2PuzzleHandler : IPuzzleHandler
{
    // Дзеркало опцій протоколу хабу: ключі payload у контракті — у нижньому
    // регістрі (ribbonColor/stickerType/code), порівняння імен без урахування
    // регістру.
    private static readonly JsonSerializerOptions DeserializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    /// <inheritdoc/>
    public int RoomIndex => 2;

    /// <inheritdoc/>
    public PuzzleResult Handle(GameRoom room, PlayerRole role, string actionType, JsonElement payload) =>
        actionType switch
        {
            ActionTypes.PackGift => PackGift(room, role, payload),
            ActionTypes.SendTube => SendTube(room, role, payload),
            ActionTypes.OpenPackage => OpenPackage(room, role, payload),
            ActionTypes.UnlockGarage => UnlockGarage(room, role, payload),
            // У грі цю гілку відсікає хаб (контракт §1.2); потрібна для прямих тестів.
            _ => UnknownAction(actionType),
        };

    private static PuzzleResult PackGift(GameRoom room, PlayerRole role, JsonElement payload)
    {
        if (role != PlayerRole.Player1)
        {
            return RoleMismatch();
        }

        var request = Deserialize<PackGiftRequest>(payload);
        if (request is not { } req
            || req.RibbonColor is not { } ribbon || !GameRules.AllowedRibbons.Contains(ribbon)
            || req.StickerType is not { } sticker || !GameRules.AllowedStickers.Contains(sticker))
        {
            return Fail("Некоректні дані дії.");
        }

        var state = room.Room2;

        // Усі подарунки вже паковано — інфо-гілка без зміни стану.
        if (state.PackedGiftsCount >= GameRules.GiftOrders.Count)
        {
            return Info("Усі подарунки вже запаковано.");
        }

        // Захист: поточного замовлення з таким індексом немає (напр. порожній
        // список) — некоректні дані.
        if (state.PackedGiftsCount >= state.GiftOrders.Count)
        {
            return Fail("Некоректні дані дії.");
        }

        var order = state.GiftOrders[state.PackedGiftsCount];
        if (!string.Equals(order.RibbonColor, ribbon, StringComparison.Ordinal)
            || !string.Equals(order.StickerType, sticker, StringComparison.Ordinal))
        {
            return new PuzzleResult(
                new ActionFeedbackDto(false, "Брак пакування! Перевірте вимоги в листі дитини.", "error"));
        }

        state.PackedGiftsCount++;
        return new PuzzleResult(
            new ActionFeedbackDto(
                true,
                $"Подарунок для {order.Name} запаковано ({state.PackedGiftsCount}/{GameRules.GiftOrders.Count}).",
                "success"));
    }

    private static PuzzleResult SendTube(GameRoom room, PlayerRole role, JsonElement payload)
    {
        if (role != PlayerRole.Player1)
        {
            return RoleMismatch();
        }

        if (payload.ValueKind != JsonValueKind.Object)
        {
            return Fail("Некоректні дані дії.");
        }

        var state = room.Room2;
        if (state.IsPackageSent)
        {
            return Info("Капсулу вже відправлено.");
        }

        // Гейт: капсула відправляється лише після пакування всіх 3 подарунків.
        if (state.PackedGiftsCount < GameRules.GiftOrders.Count)
        {
            return new PuzzleResult(
                new ActionFeedbackDto(false, "Спочатку запакуйте всі 3 подарунки.", "error"));
        }

        state.IsPackageSent = true;
        return new PuzzleResult(
            new ActionFeedbackDto(true, "Капсулу відправлено пневмопоштою!", "success"));
    }

    private static PuzzleResult OpenPackage(GameRoom room, PlayerRole role, JsonElement payload)
    {
        if (role != PlayerRole.Player2)
        {
            return RoleMismatch();
        }

        if (payload.ValueKind != JsonValueKind.Object)
        {
            return Fail("Некоректні дані дії.");
        }

        var state = room.Room2;

        // Захист: код гаража гарантовано ставиться фабрикою CreateRoom2State
        // (як захист від порожнього списку замовлень у PackGift).
        if (state.GarageCode is not { } garageCode)
        {
            return Fail("Некоректні дані дії.");
        }

        // Повтор без звуку: текст той самий, що й перше відкриття (план 5B).
        if (state.IsPackageOpened)
        {
            return Info($"У капсулі перфокарта: код від гаража {garageCode}.");
        }

        if (!state.IsPackageSent)
        {
            return new PuzzleResult(new ActionFeedbackDto(false, "Капсула ще не надійшла."));
        }

        state.IsPackageOpened = true;
        room.AddSharedNote(GameRules.GarageCodeNote(garageCode));
        return new PuzzleResult(
            new ActionFeedbackDto(true, $"У капсулі перфокарта: код від гаража {garageCode}.", "success"));
    }

    private static PuzzleResult UnlockGarage(GameRoom room, PlayerRole role, JsonElement payload)
    {
        if (role != PlayerRole.Player1)
        {
            return RoleMismatch();
        }

        var request = Deserialize<UnlockGarageRequest>(payload);
        if (request?.Code is not { } code)
        {
            return Fail("Некоректні дані дії.");
        }

        // Перевірка порожнього коду — ПЕРЕД гейтом капсули: порядок рядків §5.
        if (string.IsNullOrWhiteSpace(code))
        {
            return Fail("Введіть код.");
        }

        var state = room.Room2;

        // Гейт: код диктує перфокарта з капсули (isPackageOpened ставиться P2).
        if (!state.IsPackageOpened)
        {
            return new PuzzleResult(
                new ActionFeedbackDto(false, "Замок не реагує. Схоже, потрібен код із капсули."));
        }

        // Код кімнати (випадковий на кожну гру, §6); відсутній код (захисна
        // гілка — реальна кімната завжди має код від фабрики) → хибний ввід.
        if (state.GarageCode is { } garageCode && string.Equals(code.Trim(), garageCode, StringComparison.Ordinal))
        {
            room.CurrentRoomIndex = 3; // перехід у Кімнату 3; стан кімнат не скидуємо
            return new PuzzleResult(
                new ActionFeedbackDto(true, "Код прийнято! Двері гаража відчинено.", "success"));
        }

        return new PuzzleResult(new ActionFeedbackDto(false, "Невірний код.", "error"));
    }

    // --- Payload-рекорди дій (контракт §5; ключі — у нижньому регістрі) ---

    private sealed record PackGiftRequest(string? RibbonColor, string? StickerType);

    private sealed record UnlockGarageRequest(string? Code);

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
}
