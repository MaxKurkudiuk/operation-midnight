using System.Text.Json.Serialization;

namespace OperationMidnight.Api.Models;

/// <summary>Стан кімнати 1 «Вітальня / Комора ельфів».</summary>
public class Room1State
{
    /// <summary>Еталонний порядок кольорів гірлянди для цієї кімнати (випадково
    /// на кожну гру, ActionContract.md §6). Сервер заповнює фабрикою
    /// <c>GameRules.CreateRoom1State</c>; дефолт — класична послідовність для
    /// прямих тестових конструкцій.</summary>
    public List<string> GarlandReference { get; set; } = ["Red", "Blue", "Yellow", "Green", "Red"];
    public List<string> GarlandSequence { get; set; } = [];
    public bool IsGarlandSolved { get; set; }
    public bool IsDrawerOpen { get; set; }
    public double RadioFrequency { get; set; } = 88.0;

    /// <summary>Цільова частота радіо (випадкова на кожну гру, §6). Сервер
    /// заповнює завжди; DTO передає <c>null</c> доки <c>IsDrawerOpen == false</c>
    /// (проєкція). Дефолт для прямих тестових конструкцій — 98.5.</summary>
    public double? RadioTargetFrequency { get; set; } = 98.5;

    public bool IsRadioSolved { get; set; }
    public string ClockTime { get; set; } = "12:00";

    /// <summary>Цільовий час курантів «HH:mm» (випадковий на кожну гру, §6:
    /// година 0..23, хвилина з {00, 15, 30, 45}). Сервер заповнює фабрика
    /// <c>GameRules.CreateRoom1State</c>; DTO передає <c>null</c> доки
    /// <c>IsRadioSolved == false</c> (проєкція — розкривається разом з
    /// нотаткою). Дефолт для прямих тестових конструкцій — "03:45".</summary>
    public string? ClockTarget { get; set; } = "03:45";

    public bool IsClockSolved { get; set; }
}

/// <summary>Замовлення конвеєра (кімната 2). Вони ж — правильні відповіді пакування.</summary>
public record GiftOrder(string Name, double WeightKg, string RibbonColor, string StickerType);

/// <summary>Запис каталогу листів (кімната 2).</summary>
public record LetterEntry(string Name, string RibbonColor, string StickerType);

/// <summary>Стан кімнати 2 «Майстерня іграшок».</summary>
public class Room2State
{
    public int PackedGiftsCount { get; set; }
    public bool IsPackageSent { get; set; }
    public bool IsPackageOpened { get; set; }

    /// <summary>Код від дверей гаража (4 випадкові цифри на кожну гру, §6).
    /// Сервер генерує на створення кімнати (<c>GameRules.CreateRoom2State</c>);
    /// DTO передає <c>null</c> доки <c>R2_OPEN_PACKAGE</c> не виконано.</summary>
    public string? GarageCode { get; set; }

    public List<GiftOrder> GiftOrders { get; set; } = [];
    public List<LetterEntry> LetterArchive { get; set; } = [];
}

/// <summary>Стан кімнати 3 «Диспетчерська санчат».</summary>
public class Room3State
{
    public bool[] GeneratorSwitches { get; set; } = new bool[4];
    public int EngineTemp { get; set; } = 20;
    public int EngineVoltage { get; set; } = 110;

    /// <summary>Межі «зеленої зони» температури/напруги двигуна — варіант
    /// кімнати (§6, <c>PowerVariants</c>). Дефолти — класичні межі (70..80 /
    /// 220..240) для прямих тестових конструкцій.</summary>
    public int PowerTempMin { get; set; } = 70;
    public int PowerTempMax { get; set; } = 80;
    public int PowerVoltageMin { get; set; } = 220;
    public int PowerVoltageMax { get; set; } = 240;

    public bool IsPowerBalanced { get; set; }

    /// <summary>Код маршруту цієї кімнати «XX-NN-NN» (випадково на кожну гру,
    /// §6). Завжди у стані — радар і панель приладів читають звідси. Дефолт
    /// <c>""</c> для прямих конструкцій (порівняння ніколи не збігається).</summary>
    public string CoordinatesCode { get; set; } = "";

    public string EnteredCoordinates { get; set; } = "";
    public bool IsCoordinatesSolved { get; set; }

    [JsonIgnore]
    public DateTime? Player1LaunchAtUtc { get; set; }

    [JsonIgnore]
    public DateTime? Player2LaunchAtUtc { get; set; }

    public bool Player1LaunchPressed => Player1LaunchAtUtc.HasValue;

    public bool Player2LaunchPressed => Player2LaunchAtUtc.HasValue;
}
