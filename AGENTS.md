# AGENTS.md — Правила розробки проєкту «Операція: Північ»

## 1. Контекст проєкту
Кооперативна 2D Point & Click веб-квест кімната для 2 гравців у реальному часі.
- **Backend:** .NET 10 Web API, ASP.NET Core SignalR, In-Memory стан (`ConcurrentDictionary`, без бази даних).
- **Frontend:** Angular 21 (Standalone components, Signals, `OnPush`, `inject()`), Tailwind CSS v4.
- **Мова інтерфейсу:** Українська (усі тексти, підказки, повідомлення про помилки).

## 2. Критичні правила архітектури
1. **Server-Authoritative:** Логіка перевірки загадок живе виключно на бекенді. Клієнт викликає `PerformAction` і відображає отриманий `RoomStateDto`.
2. **Контракт — джерело істини:** `Docs/ActionContract.md` описує хаб, події, DTO, дії, payload, тексти фідбеку й константи. Змінюєш дію/DTO — спочатку оновлюєш контракт, потім `GameHub`/хендлер і `src/app/core/models/*`.
3. **Сувора типізація стану:** Не використовуй `Dictionary<string, object>` чи `dynamic` для стану гри. Використовуй типізовані класи `Room1State`, `Room2State`, `Room3State` на бекенді та дзеркальні TypeScript інтерфейси на фронтенді (camelCase у JSON). Payload дій десеріалізуй у типові `record`-и з валідацією полів.
4. **Гейти (обов'язкові передумови):** сервер відхиляє дію, якщо передумову не виконано (див. `ActionContract.md`): годинник ← `isRadioSolved`; двері гаража ← `isPackageOpened`; координати ← `isPowerBalanced`; «ПУСК» ← `isPowerBalanced && isCoordinatesSolved`. Повторна дія над уже виконаним кроком повертає `success: true` з інформаційним повідомленням і не змінює стан.
5. **Компактність файлів:** Тримай розмір одного файлу в межах 150–250 рядків. Розділяй логіку загадок по окремих класах (`Room1PuzzleHandler`, `Room2PuzzleHandler`, `Room3PuzzleHandler`). Хендлери чисті: змінюють `GameRoom` і повертають `PuzzleResult`, без `IHubContext` і без `await`.
6. **Без зовнішніх ігрових рушіїв:** Ніякого Unity, Phaser чи PixiJS. Сцена верстається через HTML + Tailwind (`aspect-video` 16:9) із позиціонуванням клікабельних зон у відсотках (`%`). Фонові ілюстрації — рівно 16:9.

## 3. Конвенції коду
### Backend (.NET 10)
- Використовуй `System.Text.Json` із `CamelCase` і `JsonStringEnumConverter` для серіалізації SignalR.
- `GameHub` тонкий: валідація `roomCode`/`playerToken`, пошук хендлера, broadcast, повернення фідбеку. Уся логіка загадок — у `Puzzles/*PuzzleHandler.cs`.
- **Фідбек:** `Task<ActionFeedbackDto> PerformAction(...)` повертає фідбек ініціатору. Подія `ActionFeedback` надсилається **лише партнеру** (`Clients.GroupExcept(roomCode, callerConnectionId)`) і лише у випадках, описаних у контракті (розсинхрон «ПУСК», «партнер натиснув ПУСК»). Події `PlayerConnectionChanged` немає.
- **Потокобезпека:** змінюй стан кімнати всередині `lock (room.SyncLock)`. Усередині lock — лише синхронна робота зі станом і побудова snapshot `RoomStateDto` (`RoomStateProjector.ToDto`, з копіюванням колекцій). **Ніколи не роби `await SendAsync` і не серіалізуй під lock** — broadcast виконуй після виходу з lock.
- **Перепідключення:** `HandleDisconnect(connectionId)` позначає гравця офлайн лише якщо `player.ConnectionId == connectionId`. `Reconnect` оновлює `ConnectionId` і повертає в SignalR-групу `roomCode`.
- **Таймер:** `GameTimerWorker` раз на ~500 мс лише перевіряє `EndsAtUtc` і переводить у `Lost` (фіксує `FinishedAtUtc`), плюс очищення старих кімнат. Щосекундних broadcast немає — таймер рахує клієнт. Після `Won` час заморожується (`FinishedAtUtc`), клієнт бере витрачений час із `elapsedSeconds`.
- **Конфіг:** `GameOptions` (`Game:RoundMinutes = 30`, `Game:LaunchWindowSeconds = 3`, `Game:RoomTtlHours = 2`). Dev-методи хабу `DevSetRoom`/`DevSetRemaining` працюють лише в `Development`. Тексти повідомлень і константи (коди, частота, замовлення) — у `ActionContract.md` та `Puzzles/GameRules.cs`/`Room*PuzzleHandler.cs`.
- **Тести:** логіка хендлерів, `RoomManager` і проєкція стану покриваються xUnit-проєктом `backend/OperationMidnight.Api.Tests`. Додав/змінив загадку — додай/онови тест.

### Git
- Розбивай зміни на коміти по **максимум 5–10 файлів** в одному. Якщо файлів більше — діли на кілька логічних комітів (скафолдинг → моделі → сервіси → хаб → тести), а не роби один великий.

### Frontend (Angular 21)
- Тільки Standalone-компоненти з `changeDetection: ChangeDetectionStrategy.OnPush`.
- Стан зберігається у `signal()` та `computed()`. Не використовуй RxJS `BehaviorSubject` там, де достатньо сигналів.
- Використовуй сучасний синтаксис шаблонів (`@if`, `@for`, `@switch`).
- **SignalR:** підключення до відносного `/hubs/game` (у dev — через `proxy.conf.json`), політика автоперепідключення — нескінченні спроби з бекофом; на `onreconnected` повторно викликай `Reconnect(roomCode, playerToken)` (групи втрачаються при розриві).
- **Таймер:** локальний відлік щосекунди від `remainingSeconds` + `performance.now()`, лише поки `status === 'InProgress'`. Витрачений час після завершення — з `elapsedSeconds` (не рахувати наново).
- **Фідбек і звук:** `lastFeedback` заповнюється з повернення `PerformAction` і з події `ActionFeedback`; тост 3 с; звук — лише за полем `feedback.sound` (`null` — без звуку). Локальні кліки — `SoundService.playClick()`. `AudioContext.resume()` на першому жесті користувача, Mute зберігається в `localStorage`.
- **Дані для UI** (замовлення, каталог листів, координати, кольори) беруться зі стану/`ActionContract.md`, а не дублюються окремими константами. Назви дій — з `src/app/core/models/action-types.ts`.

## 4. Команди перевірки після кожного кроку
- Backend: `dotnet build backend/OperationMidnight.Api`
- Backend-тести: `dotnet test backend/OperationMidnight.Api.Tests`
- Frontend: `cd frontend/escape-room-ui && npx ng build`
