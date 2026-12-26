namespace OperationMidnight.Api.Puzzles;

/// <summary>
/// Реєстр дій <c>PerformAction</c>: назви символ у символ за ActionContract.md §5
/// (дзеркало на клієнті — <c>src/app/core/models/action-types.ts</c>).
/// Хаб валідує <c>actionType</c> за цими наборами (контракт §1.2): дія, невідома
/// ніде → «Невідома дія.»; відома в іншій кімнаті → «Ця дія зараз недоступна.»
/// </summary>
public static class ActionTypes
{
    // Кімната 1 — Вітальня / Комора ельфів
    public const string PressGarlandColor = "R1_PRESS_GARLAND_COLOR";
    public const string ResetGarland = "R1_RESET_GARLAND";
    public const string TuneRadio = "R1_TUNE_RADIO";
    public const string SetClock = "R1_SET_CLOCK";

    // Кімната 2 — Майстерня іграшок
    public const string PackGift = "R2_PACK_GIFT";
    public const string SendTube = "R2_SEND_TUBE";
    public const string OpenPackage = "R2_OPEN_PACKAGE";
    public const string UnlockGarage = "R2_UNLOCK_GARAGE";

    // Кімната 3 — Диспетчерська санчат
    public const string ToggleSwitch = "R3_TOGGLE_SWITCH";
    public const string SetCoordinates = "R3_SET_COORDINATES";
    public const string PressLaunch = "R3_PRESS_LAUNCH";

    /// <summary>Дії Кімнати 1.</summary>
    public static readonly IReadOnlySet<string> Room1Actions = new HashSet<string>(StringComparer.Ordinal)
    {
        PressGarlandColor,
        ResetGarland,
        TuneRadio,
        SetClock,
    };

    /// <summary>Дії Кімнати 2.</summary>
    public static readonly IReadOnlySet<string> Room2Actions = new HashSet<string>(StringComparer.Ordinal)
    {
        PackGift,
        SendTube,
        OpenPackage,
        UnlockGarage,
    };

    /// <summary>Дії Кімнати 3.</summary>
    public static readonly IReadOnlySet<string> Room3Actions = new HashSet<string>(StringComparer.Ordinal)
    {
        ToggleSwitch,
        SetCoordinates,
        PressLaunch,
    };

    /// <summary>Дія відома — є принаймні в одній із кімнат.</summary>
    public static bool IsKnown(string actionType) =>
        Room1Actions.Contains(actionType)
        || Room2Actions.Contains(actionType)
        || Room3Actions.Contains(actionType);

    /// <summary>Дія належить зазначеній кімнаті; <paramref name="roomIndex"/> поза 1..3 → false.</summary>
    public static bool IsActionOfRoom(int roomIndex, string actionType) => roomIndex switch
    {
        1 => Room1Actions.Contains(actionType),
        2 => Room2Actions.Contains(actionType),
        3 => Room3Actions.Contains(actionType),
        _ => false,
    };
}
