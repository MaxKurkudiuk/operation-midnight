namespace OperationMidnight.Api.Models;

/// <summary>Роль гравця в кімнаті.</summary>
public enum PlayerRole
{
    None,
    Player1,
    Player2,
}

/// <summary>Життєвий цикл ігрової кімнати.</summary>
public enum GameStatus
{
    WaitingForPlayers,
    InProgress,
    Won,
    Lost,
}
