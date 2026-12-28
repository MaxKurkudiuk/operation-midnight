namespace OperationMidnight.Api.Models;

/// <summary>Гравець в ігровій кімнаті.</summary>
public class PlayerInfo
{
    public required string Name { get; init; }
    public required string Token { get; init; }
    public string? ConnectionId { get; set; }
    public bool IsConnected { get; set; }
}

/// <summary>
/// Жива ігрова кімната. Усі зміни стану виконуються всередині <c>lock (SyncLock)</c>;
/// snapshot для клієнта будує <see cref="Services.RoomStateProjector"/>.
/// </summary>
public class GameRoom
{
    public required string RoomCode { get; init; }

    /// <summary>Об'єкт синхронізації стану кімнати.</summary>
    public object SyncLock { get; } = new();

    public GameStatus Status { get; set; } = GameStatus.WaitingForPlayers;
    public int CurrentRoomIndex { get; set; } = 1;

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }

    /// <summary>
    /// Тривалість раунду кімнати у хвилинах — копія <c>GameOptions.RoundMinutes</c>
    /// на момент створення кімнати (проєкція стану не залежить від DI).
    /// </summary>
    public int RoundMinutes { get; init; } = 30;

    public PlayerInfo? Player1 { get; set; }
    public PlayerInfo? Player2 { get; set; }

    /// <summary>Наповнює <c>RoomManager.CreateRoom</c> (випадкові значення
    /// <c>GameRules.CreateRoom1State</c>: еталон гірлянди й цільова частота);
    /// дефолт <c>new()</c> — класичні значення для прямих тестових конструкцій.</summary>
    public Room1State Room1 { get; set; } = new();

    /// <summary>Наповнює <c>RoomManager.CreateRoom</c> (копії даних <c>GameRules</c>
    /// + випадковий код гаража); дефолт <c>new()</c> — для прямих тестових конструкцій.</summary>
    public Room2State Room2 { get; set; } = new();

    /// <summary>Наповнює <c>RoomManager.CreateRoom</c> (випадковий варіант
    /// «зеленої зони» і код маршруту <c>GameRules.CreateRoom3State</c>); дефолт
    /// <c>new()</c> — класичні межі для прямих тестових конструкцій.</summary>
    public Room3State Room3 { get; set; } = new();

    public List<string> SharedNotes { get; } = [];

    /// <summary>Додає спільну нотатку, якщо її ще немає (панель нотаток без дублікатів).</summary>
    public void AddSharedNote(string note)
    {
        if (!SharedNotes.Contains(note))
        {
            SharedNotes.Add(note);
        }
    }
}
