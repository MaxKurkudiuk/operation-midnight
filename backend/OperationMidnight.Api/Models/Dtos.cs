namespace OperationMidnight.Api.Models;

/// <summary>Результат <c>CreateRoom</c>/<c>JoinRoom</c>/<c>Reconnect</c>.</summary>
public record JoinResultDto
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public string? RoomCode { get; init; }
    public string? PlayerToken { get; init; }
    public PlayerRole Role { get; init; } = PlayerRole.None;
    public RoomStateDto? State { get; init; }
}

/// <summary>Фідбек гравцю за результат дії. Звук відтворюється лише за полем <see cref="Sound"/>.</summary>
public record ActionFeedbackDto(bool Success, string Message, string? Sound = null);

/// <summary>Публічна інформація про гравця (без токенів і connectionId).</summary>
public record PlayerInfoDto(string Name, bool IsConnected);

/// <summary>Повний знімок стану кімнати (подія <c>StateUpdated</c>).</summary>
public record RoomStateDto
{
    public required string RoomCode { get; init; }
    public GameStatus Status { get; init; }
    public int CurrentRoomIndex { get; init; }
    public int RemainingSeconds { get; init; }
    public int ElapsedSeconds { get; init; }
    public PlayerInfoDto? Player1 { get; init; }
    public PlayerInfoDto? Player2 { get; init; }
    public required string[] SharedNotes { get; init; }
    public required Room1State Room1 { get; init; }
    public required Room2State Room2 { get; init; }
    public required Room3State Room3 { get; init; }
}
