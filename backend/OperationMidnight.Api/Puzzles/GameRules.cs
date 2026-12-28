using System.Globalization;
using System.Security.Cryptography;
using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Puzzles;

/// <summary>
/// Ігрові константи та фабрики станів кімнат (ActionContract.md §6). Значення,
/// що рандомізуються на кожну гру (еталон гірлянди, цільова частота радіо,
/// код гаража, варіант «зеленої зони», код маршруту), генеруються фабриками
/// <c>CreateRoom1State</c> / <c>CreateRoom2State</c> / <c>CreateRoom3State</c>,
/// які викликає <c>RoomManager.CreateRoom</c>. Тут також — спільна логіка
/// перерахунку показників кімнати 3.
/// </summary>
public static class GameRules
{
    // --- Кімната 1 — Вітальня / Комора ельфів ---

    /// <summary>Кольори лампочок гірлянди у порядку домену (§5, payload <c>color</c>).</summary>
    private static readonly string[] GarlandColorPalette = ["Red", "Blue", "Yellow", "Green"];

    /// <summary>Білий список кольорів гірлянди (§5, payload <c>color</c>).</summary>
    public static readonly IReadOnlySet<string> GarlandColors =
        new HashSet<string>(GarlandColorPalette, StringComparer.Ordinal);

    /// <summary>Довжина еталона гірлянди = 5 кульок на малюнку (§6).</summary>
    public const int GarlandLength = 5;

    /// <summary>Межі діапазону частот радіо, включно (§5, <c>R1_TUNE_RADIO</c>).</summary>
    public const double RadioMinFrequency = 88.0;
    public const double RadioMaxFrequency = 100.0;

    /// <summary>Крок тюнінгу радіо (§6) = крок сітки цільової частоти.</summary>
    public const double RadioFrequencyStep = 0.5;

    /// <summary>Допуск влучення: |f − цільова| &lt; допуск → <c>isRadioSolved</c> (§5).</summary>
    public const double RadioHitTolerance = 0.01;

    /// <summary>Хвилини цільового часу курантів (§6) — лише чверті.</summary>
    private static readonly int[] ClockMinuteOptions = [0, 15, 30, 45];

    /// <summary>
    /// Нотатка, яку сервер додає після влучення в цільову частоту (§6):
    /// <c>"Радіо {f} FM: куранти пробили {time}"</c>, де <c>{f}</c> — цільова
    /// частота кімнати (формат <c>0.0</c>), <c>{time}</c> — <c>ClockTarget</c>
    /// кімнати («HH:mm»).
    /// </summary>
    public static string RadioSolvedNote(double frequency, string? clockTime) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"Радіо {frequency:0.0} FM: куранти пробили {clockTime}");

    /// <summary>
    /// Створює стан Кімнати 1: випадкові еталон гірлянди (5 кольорів рівномірно
    /// з палітри, §6), випадкова цільова частота (сітка 88.5..100.0, крок 0.5;
    /// старт 88.0 виключено, §6) і випадковий час курантів (година 0..23,
    /// хвилина з чвертей, §6).
    /// </summary>
    public static Room1State CreateRoom1State() => new()
    {
        GarlandReference = CreateGarlandReference(),
        RadioTargetFrequency = CreateRadioTargetFrequency(),
        ClockTarget = CreateClockTarget(),
    };

    private static List<string> CreateGarlandReference()
    {
        var reference = new List<string>(GarlandLength);
        for (var i = 0; i < GarlandLength; i++)
        {
            reference.Add(GarlandColorPalette[RandomNumberGenerator.GetInt32(GarlandColorPalette.Length)]);
        }

        return reference;
    }

    private static double CreateRadioTargetFrequency()
    {
        // Сітка кроку 0.5 від 88.0 до 100.0 → 24 значення (88.5..100.0);
        // старт 88.0 виключено, щоб ціль не збігалася з поточною частотою.
        var steps = (int)Math.Round((RadioMaxFrequency - RadioMinFrequency) / RadioFrequencyStep);
        return RadioMinFrequency + RadioFrequencyStep * RandomNumberGenerator.GetInt32(1, steps + 1);
    }

    /// <summary>Генерує цільовий час курантів «HH:mm» (§6): година 0..23 і
    /// хвилина з чвертей {00, 15, 30, 45} — рівномірно, 96 варіантів.</summary>
    private static string CreateClockTarget()
    {
        var hour = RandomNumberGenerator.GetInt32(0, 24);
        var minute = ClockMinuteOptions[RandomNumberGenerator.GetInt32(ClockMinuteOptions.Length)];
        return string.Create(CultureInfo.InvariantCulture, $"{hour:D2}:{minute:D2}");
    }

    // --- Кімната 2 — Майстерня іграшок ---

    /// <summary>
    /// Нотатка, яку сервер додає після відкриття капсули (§6):
    /// <c>"Перфокарта з капсули: код від гаража {code}"</c>, де <c>{code}</c> —
    /// код гаража кімнати.
    /// </summary>
    public static string GarageCodeNote(string code) =>
        $"Перфокарта з капсули: код від гаража {code}";

    /// <summary>Білий список бантів (§4/§6, payload <c>ribbonColor</c>).</summary>
    public static readonly IReadOnlySet<string> AllowedRibbons =
        new HashSet<string>(StringComparer.Ordinal) { "Red", "Gold", "Green" };

    /// <summary>Білий список наліпок (§4/§6, payload <c>stickerType</c>).</summary>
    public static readonly IReadOnlySet<string> AllowedStickers =
        new HashSet<string>(StringComparer.Ordinal) { "Snowflake", "Star", "Tree" };

    /// <summary>Замовлення конвеєра — вони ж правильні відповіді пакування (§6).</summary>
    public static readonly IReadOnlyList<GiftOrder> GiftOrders =
    [
        new("Марта", 1.2, "Green", "Star"),
        new("Максим", 3.5, "Gold", "Star"),
        new("Тарас", 0.8, "Red", "Tree"),
    ];

    /// <summary>Каталог листів для пошуку Гравцем 2: 3 реальні дитини + 5 додаткових (§6).</summary>
    public static readonly IReadOnlyList<LetterEntry> LetterArchive =
    [
        new("Марта", "Green", "Star"),
        new("Максим", "Gold", "Star"),
        new("Тарас", "Red", "Tree"),
        new("Оленка", "Red", "Snowflake"),
        new("Софійка", "Green", "Tree"),
        new("Богдан", "Gold", "Snowflake"),
        new("Даринка", "Red", "Star"),
        new("Ілля", "Green", "Snowflake"),
    ];

    /// <summary>
    /// Створює стан Кімнати 2: випадковий код гаража (4 цифри 1000–9999, §6)
    /// та копії списків замовлень і каталога (мутація стану кімнати не чіпає
    /// константи).
    /// </summary>
    public static Room2State CreateRoom2State() => new()
    {
        GarageCode = CreateGarageCode(),
        GiftOrders = [.. GiftOrders],
        LetterArchive = [.. LetterArchive],
    };

    private static string CreateGarageCode() =>
        RandomNumberGenerator.GetInt32(1000, 10000).ToString(CultureInfo.InvariantCulture);

    // --- Кімната 3 — Диспетчерська санчат ---

    /// <summary>Внески тумблерів у температуру двигуна, °C (§5, індекси 0..3).</summary>
    public static readonly IReadOnlyList<int> SwitchTempDeltas = [35, 25, 15, -10];

    /// <summary>Внески тумблерів у напругу двигуна, V (§5, індекси 0..3).</summary>
    public static readonly IReadOnlyList<int> SwitchVoltageDeltas = [60, 40, 30, 20];

    /// <summary>Базові показники двигуна за вимкнених тумблерів (§5): 20 °C / 110 V.</summary>
    public const int BaseEngineTemp = 20;
    public const int BaseEngineVoltage = 110;

    /// <summary>Алфавіт літер коду маршруту — той самий, що й у кодах кімнат
    /// (без <c>I</c> та <c>O</c>, §6).</summary>
    private const string CoordinatesLetterAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ";

    /// <summary>
    /// Створює стан Кімнати 3: випадковий варіант «зеленої зони» з колекції
    /// <see cref="PowerVariants"/> (межі → поля <see cref="Room3State"/>) і
    /// випадковий код маршруту «XX-NN-NN» (§6).
    /// </summary>
    public static Room3State CreateRoom3State()
    {
        var variant = PowerVariants.All[RandomNumberGenerator.GetInt32(PowerVariants.All.Count)];
        return new Room3State
        {
            PowerTempMin = variant.TempMin,
            PowerTempMax = variant.TempMax,
            PowerVoltageMin = variant.VoltageMin,
            PowerVoltageMax = variant.VoltageMax,
            CoordinatesCode = CreateCoordinatesCode(),
        };
    }

    /// <summary>Генерує код маршруту «XX-NN-NN»: 2 літери з алфавіту без I/O
    /// і два числа 00..99 (§6; формат як у прикладі <c>NP-90-24</c>).</summary>
    private static string CreateCoordinatesCode()
    {
        var letter1 = CoordinatesLetterAlphabet[RandomNumberGenerator.GetInt32(CoordinatesLetterAlphabet.Length)];
        var letter2 = CoordinatesLetterAlphabet[RandomNumberGenerator.GetInt32(CoordinatesLetterAlphabet.Length)];
        var number1 = RandomNumberGenerator.GetInt32(0, 100);
        var number2 = RandomNumberGenerator.GetInt32(0, 100);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{letter1}{letter2}-{number1:00}-{number2:00}");
    }

    /// <summary>
    /// Перераховує показники двигуна З нуля: сума внесків УСІХ увімкнених
    /// тумблерів плюс база (значення не накопичуються), після чого
    /// <see cref="Room3State.IsPowerBalanced"/> за «зеленою зоною» кімнати
    /// (межі варіанта — <see cref="Room3State"/>, §5/§6). Спільний для хендлера
    /// <c>R3_TOGGLE_SWITCH</c> і тестів.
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
            state.PowerTempMin <= temp && temp <= state.PowerTempMax &&
            state.PowerVoltageMin <= voltage && voltage <= state.PowerVoltageMax;
    }
}
