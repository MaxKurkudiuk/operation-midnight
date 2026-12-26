namespace OperationMidnight.Api.Services;

/// <summary>Ігрові конфігураційні параметри (секція «Game» в appsettings.json).</summary>
public class GameOptions
{
    /// <summary>Тривалість раунду, хвилини.</summary>
    public int RoundMinutes { get; set; } = 30;

    /// <summary>Вікно синхронізації натискання «ПУСК», секунди.</summary>
    public double LaunchWindowSeconds { get; set; } = 3.0;

    /// <summary>Час життя кімнати від CreatedAtUtc, години.</summary>
    public double RoomTtlHours { get; set; } = 2;
}
