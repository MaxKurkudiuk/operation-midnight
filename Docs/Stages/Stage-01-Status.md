# Стан Етапу 1 — Backend: каркас SignalR, кімнати, стан, таймер

**Статус: ✅ Виконано** · Оновлено: 2026-12-26

Посилання: план [`Stage-01-Backend-Core.md`](./Stage-01-Backend-Core.md) · протокол [`../ActionContract.md`](../ActionContract.md) · загальний план [`../EscapeRoom_Development_Plan.md`](../EscapeRoom_Development_Plan.md).
Історія: 6 комітів `db46ed4..65d1c3d` у `main` (не запушено).

## 1. Результати перевірок

- `dotnet build backend/OperationMidnight.Api` — 0 помилок / 0 попереджень (`TreatWarningsAsErrors=true`).
- `dotnet test backend/OperationMidnight.Api.Tests` — 40/40 тестів зелені.
- Дим-тест: застосунок стартує в Development на `http://localhost:5000`, POST `/hubs/game/negotiate` повертає connectionId — DI (з порожньою колекцією `IEnumerable<IPuzzleHandler>`) та активація хаба працюють.
- Критерій Stage-01 («два гравці → InProgress → DevSetRemaining(2) → Lost») покритий тестами **на рівні логіки** (JoinRoom → InProgress, проєкція часу); гілки хаба та таймера — див. «Відомий борг» у розділі 3. Жива перевірка через SignalR-клієнт — після Етапу 2.

## 2. Що виконано

### 2.1 Проєкт і конфігурація

- `backend/OperationMidnight.Api` (.NET 10 Web API): `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`; зайвих NuGet-пакетів немає.
- `Properties/launchSettings.json` — HTTP-профіль `http://localhost:5000`, `ASPNETCORE_ENVIRONMENT=Development`.
- `appsettings.json` — `Game` (RoundMinutes 30, LaunchWindowSeconds 3, RoomTtlHours 2), `Cors:AllowedOrigins` (`http://localhost:4200`).
- `Program.cs` — SignalR JSON-протокол (camelCase, `JsonStringEnumConverter`, `PropertyNameCaseInsensitive`), CORS-політика `AllowFrontend`, `GameOptions` з секції `Game`, `IRoomManager/RoomManager` (singleton), `GameTimerWorker` (hosted service), `MapHub<GameHub>("/hubs/game")`.
- `.gitignore` — bin/obj/TestResults/.vs/node_modules.

### 2.2 Моделі (`Models/`)

- `Enums.cs` — `PlayerRole`, `GameStatus` (серіалізуються рядками).
- `PuzzleStates.cs` — `Room1State`, `Room2State` (+`GiftOrder`, `LetterEntry`), `Room3State` (часи «ПУСК» — `[JsonIgnore]`, `Player*LaunchPressed` — обчислювані). Початкові значення — за контрактом §4.
- `GameRoom.cs` — `SyncLock`, `RoundMinutes` (копія `GameOptions.RoundMinutes` на момент створення), `AddSharedNote` (без дублікатів), `PlayerInfo`.
- `Dtos.cs` — `JoinResultDto`, `ActionFeedbackDto`, `PlayerInfoDto`, `RoomStateDto` (поля та форма JSON — за §4).

### 2.3 Сервіси (`Services/`)

- `RoomManager` — коди: 4 символи з `ABCDEFGHJKLMNPQRSTUVWXYZ` (без I/O) через `RandomNumberGenerator.GetInt32` + цикл `TryAdd`; валідація імені (trim, 2..20); `CreateRoom`/`JoinRoom`/`Reconnect`/`TryGetRoom`/`FindRoleByToken`/`HandleDisconnect`/`GetActiveRooms`/`RemoveExpiredRooms`; усі зміни стану під `lock (room.SyncLock)`; тексти помилок — рівно за §2; тривалість раунду копіюється в `GameRoom.RoundMinutes` при створенні й використовується в `JoinRoom`.
- `RoomStateProjector` — статичний `ToDto(GameRoom, DateTime utcNow)`: копіює всі колекції (`GarlandSequence`, `SharedNotes`, `GiftOrders`, `LetterArchive`, `GeneratorSwitches`); `remainingSeconds`/`elapsedSeconds` за §4 (WaitingForPlayers → `RoundMinutes*60`/0; InProgress → `ceil`/`floor`, не менше 0; Won/Lost → заморожено на `FinishedAtUtc`).
- `GameTimerWorker` — кожні ~500 мс: кімнати `InProgress` з `UtcNow ≥ EndsAtUtc` → `Lost`, `FinishedAtUtc = EndsAtUtc`, `StateUpdated` після виходу з lock; раз на 5 хвилин `RemoveExpiredRooms()` (перший запуск — через ~5 хв після старту); винятки логуються й не зупиняють цикл; щосекундних broadcast немає.

### 2.4 Хаб і контракт хендлерів

- `GameHub` — `CreateRoom`/`JoinRoom`/`Reconnect`: після успіху `AddToGroupAsync` (+ `StateUpdated` для Join/Reconnect); `PerformAction`: валідація в порядку §1 (кімната з нормалізацією коду → токен → статус → хендлер), snapshot під lock, `StateUpdated` у групу після lock, `ActionFeedback` лише партнеру через `GroupExcept`; `DevSetRoom`/`DevSetRemaining` лише в Development; `OnDisconnectedAsync` — офлайн лише коли `player.ConnectionId == connectionId`.
- `Puzzles/IPuzzleHandler.cs` — `PuzzleResult(Caller, Partner?)` + інтерфейс (`RoomIndex`, `Handle(room, role, actionType, payload)`); реалізацій немає (Етапи 4–6).

### 2.5 Тести (`backend/OperationMidnight.Api.Tests`, xUnit — 40 тестів)

- `RoomManagerTests` — формат/алфавіт/унікальність кодів (50 кімнат), реєстрація Player1, валідація імені (межі 2/20, trim), помилки та успіх `JoinRoom` (InProgress, StartedAt/EndsAt, нормалізація коду, стан 1800/0).
- `RoomManagerSessionTests` — `Reconnect` для всіх 4 статусів + для P2 + хибний токен/кімната/код; `HandleDisconnect` (офлайн, ігнорування старого ConnectionId, невідома конекція); `RemoveExpiredRooms` (лише прострочені; 119 хв — лишається); нормалізація `TryGetRoom`; `FindRoleByToken`.
- `RoomStateProjectorTests` — час для всіх 4 статусів (ceil/floor, ≥ 0, заморожування Won/Lost); JSON: camelCase, enum-и рядками, відсутність токенів/connectionId/часів «ПУСК»; незалежність колекцій DTO від подальших змін стану; `Player2 = null` до приєднання.

## 3. Нюанси та відхилення від Stage-01

1. **У `GameHub` немає `IOptions<GameOptions>`** — хабові вони не потрібні: конфіг читають `RoomManager` і (на Етапах 4–6) хендлери. Зафіксовано в `Stage-01` §1.5.
2. **`GameRoom.RoundMinutes`** — тривалість раунду фіксується в кімнаті при створенні (`CreateRoom` копіює `GameOptions.RoundMinutes`); `JoinRoom` бере `EndsAtUtc = now + room.RoundMinutes`, `RoomStateProjector` — `RoundMinutes * 60` для `WaitingForPlayers`. Зафіксовано в `Stage-01` §1.2/§1.3 і `ActionContract.md` §4.
3. **Тексти dev-методів** канонізовано в `ActionContract.md` §2 («Dev-методи»): `DevSetRoom` → «Кімнату переключено на {n}.»; `DevSetRemaining` → «Залишок часу встановлено: {seconds} с.», `WaitingForPlayers` → «Очікуємо приєднання другого гравця.», `Won`/`Lost` → «Гра вже завершена.», `seconds` поза `0..RoundMinutes * 60` → «Некоректні дані дії.»; помилки кімнати/токена — як у `PerformAction`.
4. **Пошук хендлера в `PerformAction`** на Етапі 1 — лише за `RoomIndex == CurrentRoomIndex`; порожня колекція → після пройденої валідації «Невідома дія.». Точне розрізнення «Невідома дія.» / «Ця дія зараз недоступна.» за `actionType` додається на Етапі 4 (`ActionTypes.Room*Actions` + `IsKnown` / `IsActionOfRoom` у хабі, див. `Stage-04` §4.1).
5. **Порядок валідації `JoinRoom`**: ім'я → код → існування кімнати → заповненість → статус (порядок таблиці помилок §2).
6. **`GiftOrders`/`LetterArchive` порожні** до Етапу 5 (`GameRules.CreateRoom2State()`); поки що DTO повертає порожні масиви.
7. **Валідація коду мягша за генерацію**: вхідний код — 4 літери A–Z (включно з I/O), а генеровані коди I/O не містять; код з I/O пройде валідацію, але дасть «Кімнату не знайдено.».
8. **Прибрано шаблонні артефакти**: `Microsoft.AspNetCore.OpenApi`, `OperationMidnight.Api.http`, `coverlet.collector` у тестах.
9. **Не-ASCII в JSON екранується** System.Text.Json (`\u043D...`) — `JSON.parse` на клієнті обробляє прозоро; це дефолтна поведінка, не баг.
10. **Проміжні коміти окремо не білдяться** — ланцюг залежностей (Program.cs → хаб → сервіси → моделі) довший за ліміт 5–10 файлів на коміт; фінальний стан білдиться і тести зелені.

### Відомий борг

- **`GameHub` не покритий автоматичними тестами** — прийняте рішення (2026-12-26), скоуп Етапу 1 не розширюємо. Scope тестів Stage-01 (§1.6) обмежений `RoomManager` і `RoomStateProjector`; SignalR-харнес для хаба планом не визначено. Без тестів лишаються гілки: `DevSetRoom`/`DevSetRemaining` (не-Development, `WaitingForPlayers`, `Won`/`Lost`, діапазон `seconds`, помилки кімнати/токена), порядок валідації й broadcast-логіка `PerformAction` (`StateUpdated`/`ActionFeedback`, `GroupExcept`), перехід `InProgress → Lost` у `GameTimerWorker` та його розклад (500 мс / 5 хв; сам `RemoveExpiredRooms` як метод протестований у `RoomManagerSessionTests`). Покриття наразі — code review + жива перевірка на Етапі 2 (acceptance-сценарій Stage-02). Якщо хаб-тести стануть потрібними — окреме завдання після Етапу 2, не в межах Етапу 1.

## 4. Що врахувати в Етапі 2 (Frontend)

- **Запуск бекенду**: `dotnet run --project backend/OperationMidnight.Api` → `http://localhost:5000` (Development через launchSettings). `proxy.conf.json`: `/hubs` → `http://localhost:5000`, `ws: true`. CORS на `http://localhost:4200` налаштовано як запасний шлях (у dev запити same-origin через проксі).
- **Контракт**: методи хаба і DTO — рівно за `ActionContract.md` §2–§4. JSON camelCase, enum-и рядками (`"InProgress"`, `"Player1"`, `"None"`).
- **Сесія**: `playerToken` з `CreateRoom`/`JoinRoom` зберігати в `sessionStorage`; на `onreconnected` — повторний `Reconnect(roomCode, playerToken)` (групи SignalR втрачаються при розриві; Reconnect працює для будь-якого статусу, включно з Won/Lost).
- **Події**: `StateUpdated` — повний snapshot у групу; `ActionFeedback` — лише партнеру. Результат `PerformAction` і подію `ActionFeedback` клієнт кладе в один сигнал `lastFeedback` (тост 3 с). Увага: коли кімната `WaitingForPlayers` або гра вже завершена, `StateUpdated` НЕ надсилається — лише повернення `PerformAction`.
- **Таймер**: локальний відлік від `remainingSeconds` + `performance.now()` лише поки `status === 'InProgress'`; після Won/Lost витрачений час брати з `elapsedSeconds` (час заморожений на сервері, `FinishedAtUtc` не «тікає»).
- **Звук**: відтворювати лише за полем `feedback.sound` (`null` — без звуку); технічні помилки завжди `sound: null`.
- **Dev-інструменти**: `DevSetRoom`/`DevSetRemaining` працюють лише за `ASPNETCORE_ENVIRONMENT=Development` (launchSettings уже встановлює).

## 5. Нотатки для Етапів 4–6 (хендлери кімнат)

- `IPuzzleHandler.Handle` викликається хабом **всередині `lock (room.SyncLock)`**: хендлер мусить бути чистим і синхронним — без `await`, без `IHubContext`, без серіалізації; лише змінює `GameRoom` і повертає `PuzzleResult`.
- Після будь-якої дії в `InProgress` хаб **завжди** розсилає `StateUpdated` у групу (навіть якщо хендлер повернув `success: false` або дія невідома) — хендлер нічого не транслює сам.
- `PuzzleResult.Partner` хаб надсилає через `GroupExcept(roomCode, callerConnectionId)` — лише сценарії «ПУСК» (§5 контракту).
- На Етапі 4 `GameHub` додатково перевіряє `actionType` через `ActionTypes` (`IsKnown` / `IsActionOfRoom`) до пошуку хендлера; інтерфейс `IPuzzleHandler` не змінюється. Хендлери мають `default`-гілку для прямих тестів: `ActionTypes.IsKnown(actionType)` → «Ця дія зараз недоступна.», інакше → «Невідома дія.».
- `Room3PuzzleHandler` читає `GameOptions.LaunchWindowSeconds` — через `IOptions<GameOptions>` у конструкторі; хендлери реєструвати `AddSingleton<IPuzzleHandler, ...>()` у `Program.cs`.
- Етап 4: `ActionTypes.cs` + `GameRules.cs`; назви дій — символ у символ як у фронтендовому `action-types.ts`. Етап 5: `GameRules.CreateRoom2State()` (3 замовлення, 8 записів каталогу).
- Нотатки сервера додавати через `room.AddSharedNote` (без дублікатів): «Радіо 104.5 FM: куранти пробили 03:45», «Перфокарта з капсули: код від гаража 2027».
- Тести хендлерів додавати в `OperationMidnight.Api.Tests` (патерн: пряме конструювання `GameRoom`, `Options.Create(new GameOptions { ... })`).
