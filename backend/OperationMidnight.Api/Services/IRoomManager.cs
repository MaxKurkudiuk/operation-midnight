using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Services;

/// <summary>In-memory менеджер ігрових кімнат: життєвий цикл, коди, reconnect/disconnect.</summary>
public interface IRoomManager
{
    JoinResultDto CreateRoom(string playerName, string connectionId);

    JoinResultDto JoinRoom(string roomCode, string playerName, string connectionId);

    JoinResultDto Reconnect(string roomCode, string playerToken, string newConnectionId);

    bool TryGetRoom(string roomCode, out GameRoom room);

    PlayerRole FindRoleByToken(GameRoom room, string playerToken);

    GameRoom? HandleDisconnect(string connectionId);

    IReadOnlyCollection<GameRoom> GetActiveRooms();

    void RemoveExpiredRooms();
}
