namespace OperationMidnight.Api.Puzzles;

/// <summary>
/// Варіант «зеленої зони» живлення кімнати 3 (ActionContract.md §5/§6):
/// бітова маска правильних тумблерів (біт <c>i</c> — тумблер з індексом <c>i</c>,
/// 0..3) і межі температури/напруги. Кожен варіант гарантує ЄДИНУ валідну
/// комбінацію серед усіх 16 (перевіряє <c>GameRulesTests</c>): внески тумблерів
/// фіксовані (<see cref="GameRules.SwitchTempDeltas"/> /
/// <see cref="GameRules.SwitchVoltageDeltas"/>, база 20 °C / 110 V), тому межі
/// підібрані так, що в прямокутник (T-межі × V-межі) потрапляє лише сума
/// внесків маски варіанта. Межі покриває шкала панелі приладів (0..100 °C /
/// 0..260 V).
/// </summary>
/// <param name="SwitchMask">Бітова маска правильних тумблерів (біт i — тумблер i).</param>
/// <param name="TempMin">Мінімальна температура «зеленої зони», °C (включно).</param>
/// <param name="TempMax">Максимальна температура «зеленої зони», °C (включно).</param>
/// <param name="VoltageMin">Мінімальна напруга «зеленої зони», V (включно).</param>
/// <param name="VoltageMax">Максимальна напруга «зеленої зони», V (включно).</param>
public sealed record PowerVariant(int SwitchMask, int TempMin, int TempMax, int VoltageMin, int VoltageMax);

/// <summary>
/// Колекція варіантів «зеленої зони» генератора (ActionContract.md §6).
/// Кімната випадково обирає один варіант на створення
/// (<see cref="GameRules.CreateRoom3State"/>); межі варіанта — у
/// <see cref="Models.Room3State"/> і використовуються
/// <see cref="GameRules.RecalculatePower"/>.
/// </summary>
public static class PowerVariants
{
    /// <summary>Усі перевірені варіанти (§6). Порядок = номери рядів у таблиці контракту.</summary>
    public static readonly IReadOnlyList<PowerVariant> All =
    [
        new(0b1011, 70, 80, 220, 240),   // 1: тумблери 1, 2, 4 → 70 °C / 230 V (класичний)
        new(0b0111, 90, 100, 232, 245),  // 2: тумблери 1, 2, 3 → 95 °C / 240 V
        new(0b1111, 82, 90, 243, 260),   // 3: тумблери 1, 2, 3, 4 → 85 °C / 260 V
        new(0b0011, 75, 82, 205, 215),   // 4: тумблери 1, 2 → 80 °C / 210 V
        new(0b1101, 56, 64, 215, 225),   // 5: тумблери 1, 3, 4 → 60 °C / 220 V
        new(0b1110, 45, 55, 195, 205),   // 6: тумблери 2, 3, 4 → 50 °C / 200 V
        new(0b0101, 65, 75, 195, 205),   // 7: тумблери 1, 3 → 70 °C / 200 V
        new(0b1001, 40, 50, 185, 195),   // 8: тумблери 1, 4 → 45 °C / 190 V
    ];
}
