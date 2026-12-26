namespace OperationMidnight.Api.Puzzles;

/// <summary>
/// Ігрові константи кімнат (ActionContract.md §6). Наразі — лише Кімната 1;
/// Етапи 5–6 розширюють файл константами Кімнат 2–3 (замовлення конвеєра,
/// каталог листів, ефекти тумблерів).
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
}
