using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Puzzles;

/// <summary>
/// Ігрові константи кімнат (ActionContract.md §6): Кімнати 1–3 — еталони
/// загадок, константи гри та спільна логіка перерахунку показників.
/// </summary>
public static class GameRules
{
    // --- Кімната 1 — Вітальня / Комора ельфів ---

    /// <summary>Еталонний порядок кольорів гірлянди (§5, <c>R1_PRESS_GARLAND_COLOR</c>).</summary>
    public static readonly IReadOnlyList<string> GarlandReference =
        new[] { "Red", "Blue", "Yellow", "Green", "Red" };

    /// <summary>Білий список кольорів гірлянди (§5, payload <c>color</c>).</summary>
    public static readonly IReadOnlySet<string> GarlandColors =
        new HashSet<string>(StringComparer.Ordinal) { "Red", "Blue", "Yellow", "Green" };

    /// <summary>Цільова частота радіо, FM (§6).</summary>
    public const double RadioTargetFrequency = 104.5;

    /// <summary>Межі діапазону частот радіо, включно (§5, <c>R1_TUNE_RADIO</c>).</summary>
    public const double RadioMinFrequency = 88.0;
    public const double RadioMaxFrequency = 108.0;

    /// <summary>Допуск влучення: |f − цільова| &lt; допуск → <c>isRadioSolved</c> (§5).</summary>
    public const double RadioHitTolerance = 0.01;

    /// <summary>Час, який мають показати куранти (§6): 03:45.</summary>
    public const int ClockHour = 3;
    public const int ClockMinute = 45;

    /// <summary>Нотатка, яку сервер додає після влучення в 104.5 FM (§6).</summary>
    public const string RadioSolvedNote = "Радіо 104.5 FM: куранти пробили 03:45";

    // --- Кімната 2 — Майстерня іграшок ---

    /// <summary>Код від дверей гаража (§6, <c>R2_UNLOCK_GARAGE</c>).</summary>
    public const string GarageCode = "2027";

    /// <summary>Нотатка, яку сервер додає після відкриття капсули (§6).</summary>
    public const string GarageCodeNote = "Перфокарта з капсули: код від гаража 2027";

    /// <summary>Білий список бантів (§4/§6, payload <c>ribbonColor</c>).</summary>
    public static readonly IReadOnlySet<string> AllowedRibbons =
        new HashSet<string>(StringComparer.Ordinal) { "Red", "Gold", "Green" };

    /// <summary>Білий список наліпок (§4/§6, payload <c>stickerType</c>).</summary>
    public static readonly IReadOnlySet<string> AllowedStickers =
        new HashSet<string>(StringComparer.Ordinal) { "Snowflake", "Star", "Tree" };

    /// <summary>Замовлення конвеєра — вони ж правильні відповіді пакування (§6).</summary>
    public static readonly IReadOnlyList<GiftOrder> GiftOrders =
    [
        new("Оленка", 1.2, "Red", "Snowflake"),
        new("Максим", 3.5, "Gold", "Star"),
        new("Софійка", 0.8, "Green", "Tree"),
    ];

    /// <summary>Каталог листів для пошуку Гравцем 2: 3 реальні дитини + 5 додаткових (§6).</summary>
    public static readonly IReadOnlyList<LetterEntry> LetterArchive =
    [
        new("Оленка", "Red", "Snowflake"),
        new("Максим", "Gold", "Star"),
        new("Софійка", "Green", "Tree"),
        new("Богдан", "Gold", "Snowflake"),
        new("Даринка", "Red", "Star"),
        new("Ілля", "Green", "Snowflake"),
        new("Марта", "Green", "Star"),
        new("Тарас", "Red", "Tree"),
    ];

    /// <summary>
    /// Створює стан Кімнати 2: кожна кімната отримує власні копії списків
    /// замовлень і каталога (мутація стану кімнати не чіпає константи).
    /// </summary>
    public static Room2State CreateRoom2State() => new()
    {
        GiftOrders = [.. GiftOrders],
        LetterArchive = [.. LetterArchive],
    };

    // --- Кімната 3 — Диспетчерська санчат ---

    /// <summary>Внески тумблерів у температуру двигуна, °C (§5, індекси 0..3).</summary>
    public static readonly IReadOnlyList<int> SwitchTempDeltas = [35, 25, 15, -10];

    /// <summary>Внески тумблерів у напругу двигуна, V (§5, індекси 0..3).</summary>
    public static readonly IReadOnlyList<int> SwitchVoltageDeltas = [60, 40, 30, 20];

    /// <summary>Базові показники двигуна за вимкнених тумблерів (§5): 20 °C / 110 V.</summary>
    public const int BaseEngineTemp = 20;
    public const int BaseEngineVoltage = 110;

    /// <summary>Зелена зона живлення (§5): 70..80 °C і 220..240 V, включно.</summary>
    public const int PowerTempMin = 70;
    public const int PowerTempMax = 80;
    public const int PowerVoltageMin = 220;
    public const int PowerVoltageMax = 240;

    /// <summary>
    /// Код маршруту радара у нормалізованій формі для порівняння (§6:
    /// «NP-90-24» → upper-регістр, без пробілів і дефісів → «NP9024»).
    /// </summary>
    public const string CoordinatesCode = "NP9024";

    /// <summary>
    /// Перераховує показники двигуна З нуля: сума внесків УСІХ увімкнених
    /// тумблерів плюс база (значення не накопичуються), після чого
    /// <see cref="Room3State.IsPowerBalanced"/> за подвійною зеленою зоною (§5).
    /// Спільний для хендлера <c>R3_TOGGLE_SWITCH</c> і тестів.
    /// </summary>
    public static void RecalculatePower(Room3State state)
    {
        var temp = BaseEngineTemp;
        var voltage = BaseEngineVoltage;
        for (var i = 0; i < state.GeneratorSwitches.Length; i++)
        {
            if (!state.GeneratorSwitches[i])
            {
                continue;
            }

            temp += SwitchTempDeltas[i];
            voltage += SwitchVoltageDeltas[i];
        }

        state.EngineTemp = temp;
        state.EngineVoltage = voltage;
        state.IsPowerBalanced =
            PowerTempMin <= temp && temp <= PowerTempMax &&
            PowerVoltageMin <= voltage && voltage <= PowerVoltageMax;
    }
}
