# Етап 1: Backend — Каркас SignalR, кімнати та таймер

## Мета етапу
Створити .NET 10 Web API проєкт із SignalR Hub для управління ігровими сесіями на 2 гравців, розподілу ролей, підтримки перепідключення, snapshot-проєкції стану, фонового контролю часу (30 хвилин) та xUnit-тестами. Усі типи, поля DTO, тексти повідомлень і константи — за [`Docs/ActionContract.md`](../ActionContract.md).

## Кроки реалізації

### Крок 1.1: Ініціалізація проєкту та конфігурація `Program.cs`
1. Створи Web API проєкт у `backend/OperationMidnight.Api` (`.NET 10`). У `.csproj`: `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
2. У `Properties/launchSettings.json` зафіксуй HTTP-профіль на `http://localhost:5000` (цей порт очікує `proxy.conf.json` фронтенду).
3. У `appsettings.json` додай секції:
   ```json
   "Game": { "RoundMinutes": 30, "LaunchWindowSeconds": 3, "RoomTtlHours": 2 },
   "Cors": { "AllowedOrigins": [ "http://localhost:4200" ] }
   ```
4. У `Program.cs` налаштуй:
   - `AddSignalR().AddJsonProtocol(o => { o.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase; o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()); })` (увімкни `PropertyNameCaseInsensitive` для вхідних payload).
   - `builder.Services.Configure<GameOptions>(builder.Configuration.GetSection("Game"))`.
   - CORS-політику `AllowFrontend`: `WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()`, де `origins` — з `Cors:AllowedOrigins`. У dev фронтенд ходить через проксі (same-origin), тому CORS — лише запасний шлях.
   - `AddSingleton<IRoomManager, RoomManager>()` і `AddHostedService<GameTimerWorker>()`. Хендлери `IPuzzleHandler` реєструються в міру створення кімнат: `Room1PuzzleHandler` — у Етапі 4, `Room2PuzzleHandler` — у Етапі 5, `Room3PuzzleHandler` — у Етапі 6 (`AddSingleton<IPuzzleHandler, ...>()`). На цьому етапі колекція хендлерів може бути порожньою.
   - `app.UseCors("AllowFrontend");` та `app.MapHub<GameHub>("/hubs/game");`.
5. Створи в корені репозиторію `.gitignore`: `bin/`, `obj/`, `TestResults/`, `*.user`, `.vs/`, `node_modules/` (фронтенд на Етапі 2 доповнить `dist/`, `.angular/`).

### Крок 1.2: Моделі даних (`Models/` + `Services/GameOptions.cs`)
1. **`Enums.cs`**: `PlayerRole` (`None`, `Player1`, `Player2`), `GameStatus` (`WaitingForPlayers`, `InProgress`, `Won`, `Lost`).
2. **`PuzzleStates.cs`** — рівно за полями з `ActionContract.md`:
   - `Room1State`: `List<string> GarlandSequence = []`, `bool IsGarlandSolved`, `bool IsDrawerOpen`, `double RadioFrequency = 88.0`, `bool IsRadioSolved`, `string ClockTime = "12:00"`, `bool IsClockSolved`.
   - `Room2State`: `int PackedGiftsCount`, `bool IsPackageSent`, `bool IsPackageOpened`, `List<GiftOrder> GiftOrders` (3), `List<LetterEntry> LetterArchive` (8). Записи `GiftOrder(string Name, double WeightKg, string RibbonColor, string StickerType)` і `LetterEntry(string Name, string RibbonColor, string StickerType)`. Поля `CurrentGiftIndex` **немає** — індекс поточного замовлення = `PackedGiftsCount`. Наповнення списків — через `GameRules.CreateRoom2State()` (з'явиться на Етапі 5); на Етапі 1 достатньо порожніх ініціалізованих списків.
   - `Room3State`: `bool[] GeneratorSwitches = new bool[4]`, `int EngineTemp = 20`, `int EngineVoltage = 110`, `bool IsPowerBalanced`, `string EnteredCoordinates = ""`, `bool IsCoordinatesSolved`, `[JsonIgnore] DateTime? Player1LaunchAtUtc`, `[JsonIgnore] DateTime? Player2LaunchAtUtc`, обчислювані `bool Player1LaunchPressed => Player1LaunchAtUtc.HasValue`, `bool Player2LaunchPressed => Player2LaunchAtUtc.HasValue`.
3. **`GameRoom.cs`**: `string RoomCode`, `object SyncLock = new()`, `GameStatus Status`, `int CurrentRoomIndex = 1`, `DateTime CreatedAtUtc`, `DateTime? StartedAtUtc`, `DateTime? FinishedAtUtc`, `DateTime? EndsAtUtc`, `int RoundMinutes` (копія `GameOptions.RoundMinutes` на момент створення кімнати — для `WaitingForPlayers` у `RoomStateProjector` і для `EndsAtUtc` у `JoinRoom`), `PlayerInfo? Player1`, `PlayerInfo? Player2`, `Room1State Room1`, `Room2State Room2`, `Room3State Room3`, `List<string> SharedNotes = []`. `PlayerInfo`: `string Name`, `string Token`, `string? ConnectionId`, `bool IsConnected`. Метод `AddSharedNote(string note)` додає нотатку лише якщо її ще немає.
4. **`Dtos.cs`**: `JoinResultDto`, `ActionFeedbackDto(bool Success, string Message, string? Sound = null)`, `PlayerInfoDto(string Name, bool IsConnected)`, `RoomStateDto` — повний набір полів із `ActionContract.md` (§4).
5. **`Services/GameOptions.cs`**: `RoundMinutes = 30`, `LaunchWindowSeconds = 3.0`, `RoomTtlHours = 2`.

### Крок 1.3: `RoomManager` (`Services/IRoomManager.cs`, `Services/RoomManager.cs`)
`ConcurrentDictionary<string, GameRoom>` + `IOptions<GameOptions>`. Усі зміни стану — під `lock (room.SyncLock)`:
- Генерація коду: 4 символи з алфавіту `ABCDEFGHJKLMNPQRSTUVWXYZ` (без `I`/`O`) через `RandomNumberGenerator.GetInt32`; цикл `TryAdd` до успіху.
- `JoinResultDto CreateRoom(string playerName, string connectionId)` — валідує ім'я (trim, 2..20) → `Player1` з токеном `Guid.NewGuid().ToString("N")`, `Status = WaitingForPlayers`, `CreatedAtUtc = now`, `RoundMinutes = опції.RoundMinutes`.
- `JoinResultDto JoinRoom(string roomCode, string playerName, string connectionId)` — нормалізує код, перевіряє існування, `Player2 == null`, `Status == WaitingForPlayers`; ставить `Player2`, `Status = InProgress`, `StartedAtUtc = now`, `EndsAtUtc = now + room.RoundMinutes`.
- `JoinResultDto Reconnect(string roomCode, string playerToken, string newConnectionId)` — знаходить гравця за токеном, оновлює `ConnectionId`, `IsConnected = true`; працює для будь-якого статусу.
- `bool TryGetRoom(string roomCode, out GameRoom room)` — нормалізація коду.
- `PlayerRole FindRoleByToken(GameRoom room, string playerToken)` — під lock; `None`, якщо не знайдено.
- `GameRoom? HandleDisconnect(string connectionId)` — знаходить гравця; позначає `IsConnected = false` **лише якщо `player.ConnectionId == connectionId`** і повертає кімнату (інакше `null`).
- `IReadOnlyCollection<GameRoom> GetActiveRooms()` — snapshot значень словника.
- `void RemoveExpiredRooms()` — видаляє кімнати, старші за `RoomTtlHours` від `CreatedAtUtc`.
- Після змін, що повертають `JoinResultDto`, стан (`State`) формується через `RoomStateProjector.ToDto` під тим самим lock.

### Крок 1.4: `RoomStateProjector` (`Services/RoomStateProjector.cs`)
Статичний клас `RoomStateDto ToDto(GameRoom room, DateTime utcNow)` (викликається під lock):
- Копіює колекції (`GarlandSequence.ToArray()`, `GeneratorSwitches.ToArray()`, `SharedNotes.ToArray()`, `GiftOrders`/`LetterArchive` — нові масиви), щоб DTO можна було серіалізувати поза lock.
- `PlayerInfoDto` містить лише `name` і `isConnected` (без токенів і `connectionId`).
- `remainingSeconds` / `elapsedSeconds` — точно за правилами з контракту (§4, `RoomStateDto`):
  - `WaitingForPlayers`: `remaining = RoundMinutes * 60`, `elapsed = 0`;
  - `InProgress`: `remaining = max(0, ceil((EndsAtUtc - utcNow).TotalSeconds))`, `elapsed = max(0, floor((utcNow - StartedAtUtc).TotalSeconds))`;
  - `Won`/`Lost`: обидва значення заморожені на `FinishedAtUtc` (`remaining = max(0, ceil((EndsAtUtc - FinishedAtUtc).TotalSeconds))`, `elapsed = floor((FinishedAtUtc - StartedAtUtc).TotalSeconds)`).

### Крок 1.5: Сигнатурний каркас хаб-методів і `GameTimerWorker`
- **`Hubs/GameHub.cs`** створи за контрактом: `CreateRoom`, `JoinRoom`, `Reconnect`, `PerformAction`, `DevSetRoom`/`DevSetRemaining` (лише коли `IHostEnvironment.IsDevelopment()`, інакше `{ false, "Невідома дія." }`). Залежності хабу: `IRoomManager`, `IEnumerable<IPuzzleHandler>`, `IHostEnvironment`. `IOptions<GameOptions>` хабові не потрібен — опції читають `RoomManager` і хендлери кімнат. Тексти та ефекти dev-методів — за контрактом §2 («Dev-методи»).
  - `PerformAction` уже зараз реалізує валідацію з §1 контракту: нормалізація коду → кімната → токен → статус → пошук хендлера за `RoomIndex == room.CurrentRoomIndex`. Поки колекція хендлерів порожня, будь-яка дія після пройденої валідації повертає `{ false, "Невідома дія." }` — окремого стаб-повідомлення «Дію отримано» немає. Точне розрізнення «`Ця дія зараз недоступна.` / `Невідома дія.`» за `actionType` додається на Етапі 4 разом із `ActionTypes` (див. Stage-04). Після виклику хендлера: snapshot під lock → `StateUpdated` у групу → за наявності `Partner` — `ActionFeedback` партнеру через `Clients.GroupExcept(roomCode, Context.ConnectionId)` → повернення `Caller`.
  - Після успішного `CreateRoom`/`JoinRoom`/`Reconnect` — `Groups.AddToGroupAsync(Context.ConnectionId, roomCode)`. Після `JoinRoom` і `Reconnect` — `StateUpdated` у групу.
  - `OnDisconnectedAsync`: `room = manager.HandleDisconnect(Context.ConnectionId)`; якщо не `null` — snapshot і `StateUpdated` у групу.
  - **Broadcast і серіалізація — тільки після виходу з lock.**
- **`Services/GameTimerWorker.cs`** (`BackgroundService`):
  - Кожні ~500 мс: для кожної кімнати з `GetActiveRooms()` під lock перевірити `Status == InProgress && utcNow >= EndsAtUtc`; якщо так — `Status = Lost`, `FinishedAtUtc = EndsAtUtc`, взяти snapshot; після lock — `StateUpdated` у групу. Щосекундних broadcast немає.
  - Раз на 5 хвилин — `RemoveExpiredRooms()`.
  - Винятки логуються й не зупиняють цикл.

### Крок 1.6: Тести (`backend/OperationMidnight.Api.Tests`, xUnit)
Створи проєкт тестів (посилання на `OperationMidnight.Api`) і покрий:
- `RoomManager`: формат/алфавіт/унікальність кодів; валідація імені; `JoinRoom` у повну кімнату, у кімнату не в `WaitingForPlayers`, у неіснуючу; `Reconnect` для `WaitingForPlayers`/`InProgress`/`Won`/`Lost` і з невірним токеном; `HandleDisconnect` ігнорує старий `ConnectionId`, якщо гравець уже перепідключився; `RemoveExpiredRooms` видаляє лише прострочені.
- `RoomStateProjector`: `remainingSeconds`/`elapsedSeconds` для `WaitingForPlayers`, `InProgress`, `Won` (заморожені після `FinishedAtUtc`), `Lost`; відсутність токенів/`connectionId` у DTO; незалежність DTO від подальших змін стану (копії колекцій).

## Критерій перевірки
1. `dotnet build backend/OperationMidnight.Api` — без помилок і попереджень.
2. `dotnet test backend/OperationMidnight.Api.Tests` — усі тести зелені.
3. Після Етапу 2 (або тестовим SignalR-клієнтом): кімната створюється, другий гравець приєднується → `Status = InProgress`, `remainingSeconds` відраховується від `EndsAtUtc`, після `DevSetRemaining(2)` кімната переходить у `Lost`, `elapsedSeconds` заморожується.
