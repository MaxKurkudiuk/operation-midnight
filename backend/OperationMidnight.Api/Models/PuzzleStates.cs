using System.Text.Json.Serialization;

namespace OperationMidnight.Api.Models;

/// <summary>Стан кімнати 1 «Вітальня / Комора ельфів».</summary>
public class Room1State
{
    public List<string> GarlandSequence { get; set; } = [];
    public bool IsGarlandSolved { get; set; }
    public bool IsDrawerOpen { get; set; }
    public double RadioFrequency { get; set; } = 88.0;
    public bool IsRadioSolved { get; set; }
    public string ClockTime { get; set; } = "12:00";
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
    public List<GiftOrder> GiftOrders { get; set; } = [];
    public List<LetterEntry> LetterArchive { get; set; } = [];
}

/// <summary>Стан кімнати 3 «Диспетчерська санчат».</summary>
public class Room3State
{
    public bool[] GeneratorSwitches { get; set; } = new bool[4];
    public int EngineTemp { get; set; } = 20;
    public int EngineVoltage { get; set; } = 110;
    public bool IsPowerBalanced { get; set; }
    public string EnteredCoordinates { get; set; } = "";
    public bool IsCoordinatesSolved { get; set; }

    [JsonIgnore]
    public DateTime? Player1LaunchAtUtc { get; set; }

    [JsonIgnore]
    public DateTime? Player2LaunchAtUtc { get; set; }

    public bool Player1LaunchPressed => Player1LaunchAtUtc.HasValue;

    public bool Player2LaunchPressed => Player2LaunchAtUtc.HasValue;
}
