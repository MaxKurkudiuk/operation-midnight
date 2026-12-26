using System.Text.Json;
using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Puzzles;

/// <summary>Результат обробки дії: фідбек ініціатору і (опційно) фідбек партнеру.</summary>
public sealed record PuzzleResult(ActionFeedbackDto Caller, ActionFeedbackDto? Partner = null);

/// <summary>
/// Чистий синхронний хендлер загадок кімнати: змінює <see cref="GameRoom"/> і повертає
/// <see cref="PuzzleResult"/>. Без IHubContext, без await, без серіалізації —
/// broadcast виконує GameHub після виходу з lock (ActionContract.md §1.5).
/// </summary>
public interface IPuzzleHandler
{
    /// <summary>Номер кімнати (1..3), до загадок якої належить хендлер.</summary>
    int RoomIndex { get; }

    PuzzleResult Handle(GameRoom room, PlayerRole role, string actionType, JsonElement payload);
}
