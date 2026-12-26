using OperationMidnight.Api.Models;

namespace OperationMidnight.Api.Services;

/// <summary>
/// Проєкція <see cref="GameRoom"/> у <see cref="RoomStateDto"/> для клієнта.
/// Викликатися під <c>lock (room.SyncLock)</c>: колекції копіюються, тож DTO
/// можна безпечно серіалізувати та розсилати поза lock.
/// </summary>
public static class RoomStateProjector
{
    public static RoomStateDto ToDto(GameRoom room, DateTime utcNow)
    {
        var (remainingSeconds, elapsedSeconds) = ComputeTime(room, utcNow);

        return new RoomStateDto
        {
            RoomCode = room.RoomCode,
            Status = room.Status,
            CurrentRoomIndex = room.CurrentRoomIndex,
            RemainingSeconds = remainingSeconds,
            ElapsedSeconds = elapsedSeconds,
            Player1 = ToPlayerDto(room.Player1),
            Player2 = ToPlayerDto(room.Player2),
            SharedNotes = room.SharedNotes.ToArray(),
            Room1 = new Room1State
            {
                GarlandSequence = [.. room.Room1.GarlandSequence],
                IsGarlandSolved = room.Room1.IsGarlandSolved,
                IsDrawerOpen = room.Room1.IsDrawerOpen,
                RadioFrequency = room.Room1.RadioFrequency,
                IsRadioSolved = room.Room1.IsRadioSolved,
                ClockTime = room.Room1.ClockTime,
                IsClockSolved = room.Room1.IsClockSolved,
            },
            Room2 = new Room2State
            {
                PackedGiftsCount = room.Room2.PackedGiftsCount,
                IsPackageSent = room.Room2.IsPackageSent,
                IsPackageOpened = room.Room2.IsPackageOpened,
                GiftOrders = [.. room.Room2.GiftOrders],
                LetterArchive = [.. room.Room2.LetterArchive],
            },
            Room3 = new Room3State
            {
                GeneratorSwitches = room.Room3.GeneratorSwitches.ToArray(),
                EngineTemp = room.Room3.EngineTemp,
                EngineVoltage = room.Room3.EngineVoltage,
                IsPowerBalanced = room.Room3.IsPowerBalanced,
                EnteredCoordinates = room.Room3.EnteredCoordinates,
                IsCoordinatesSolved = room.Room3.IsCoordinatesSolved,
                Player1LaunchAtUtc = room.Room3.Player1LaunchAtUtc,
                Player2LaunchAtUtc = room.Room3.Player2LaunchAtUtc,
            },
        };
    }

    private static PlayerInfoDto? ToPlayerDto(PlayerInfo? player) =>
        player is null ? null : new PlayerInfoDto(player.Name, player.IsConnected);

    /// <summary>
    /// Часові поля за ActionContract.md §4:
    /// WaitingForPlayers — повний раунд і 0 витраченого;
    /// InProgress — ceil(EndsAtUtc − utcNow) і floor(utcNow − StartedAtUtc), не менше 0;
    /// Won/Lost — заморожені на FinishedAtUtc.
    /// </summary>
    private static (int RemainingSeconds, int ElapsedSeconds) ComputeTime(GameRoom room, DateTime utcNow)
    {
        return room.Status switch
        {
            GameStatus.WaitingForPlayers => (room.RoundMinutes * 60, 0),

            GameStatus.InProgress => (
                room.EndsAtUtc is DateTime endsAtUtc
                    ? Math.Max(0, (int)Math.Ceiling((endsAtUtc - utcNow).TotalSeconds))
                    : room.RoundMinutes * 60,
                room.StartedAtUtc is DateTime startedAtUtc
                    ? Math.Max(0, (int)Math.Floor((utcNow - startedAtUtc).TotalSeconds))
                    : 0),

            GameStatus.Won or GameStatus.Lost => (
                room.EndsAtUtc is DateTime endedAtUtc && room.FinishedAtUtc is DateTime finishedAtUtc
                    ? Math.Max(0, (int)Math.Ceiling((endedAtUtc - finishedAtUtc).TotalSeconds))
                    : room.RoundMinutes * 60,
                room.StartedAtUtc is DateTime startedAtUtc && room.FinishedAtUtc is DateTime finishedFinishedAtUtc
                    ? Math.Max(0, (int)Math.Floor((finishedFinishedAtUtc - startedAtUtc).TotalSeconds))
                    : 0),

            _ => (room.RoundMinutes * 60, 0),
        };
    }
}
