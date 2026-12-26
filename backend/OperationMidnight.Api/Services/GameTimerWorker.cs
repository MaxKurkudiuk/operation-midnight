using Microsoft.AspNetCore.SignalR;
using OperationMidnight.Api.Hubs;
using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Services;

/// <summary>
/// Фоновий контроль часу: раз на ~500 мс переводить прострочені кімнати (InProgress,
/// utcNow ≥ EndsAtUtc) у Lost із фіксацією FinishedAtUtc = EndsAtUtc і розсилає
/// StateUpdated; раз на 5 хвилин видаляє прострочені кімнати.
/// Щосекундних broadcast немає — таймер рахує клієнт.
/// </summary>
public class GameTimerWorker(IRoomManager manager, IHubContext<GameHub> hubContext, ILogger<GameTimerWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(5);

    private DateTime _nextCleanupUtc = DateTime.UtcNow.Add(CleanupInterval);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpiredRoomsAsync();

                if (DateTime.UtcNow >= _nextCleanupUtc)
                {
                    manager.RemoveExpiredRooms();
                    _nextCleanupUtc = DateTime.UtcNow.Add(CleanupInterval);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Помилка фонового контролю ігрових кімнат.");
            }

            try
            {
                await Task.Delay(TickInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ProcessExpiredRoomsAsync()
    {
        var utcNow = DateTime.UtcNow;

        foreach (var room in manager.GetActiveRooms())
        {
            try
            {
                await MarkLostIfNeededAsync(room, utcNow);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Помилка позначення кімнати {RoomCode} як Lost.", room.RoomCode);
            }
        }
    }

    private async Task MarkLostIfNeededAsync(GameRoom room, DateTime utcNow)
    {
        RoomStateDto snapshot;

        lock (room.SyncLock)
        {
            if (room.Status != GameStatus.InProgress || room.EndsAtUtc is null || utcNow < room.EndsAtUtc.Value)
            {
                return;
            }

            room.Status = GameStatus.Lost;
            room.FinishedAtUtc = room.EndsAtUtc;
            snapshot = RoomStateProjector.ToDto(room, utcNow);
        }

        // Broadcast — виключно після виходу з lock.
        await hubContext.Clients.Group(room.RoomCode).SendAsync("StateUpdated", snapshot);
    }
}
