# Етап 2: Frontend — Каркас Angular 21, SignalR сервіс та Лобі

## Мета етапу
Налаштувати Angular 21 з Tailwind CSS v4, реалізувати реактивний клієнтський сервіс для зв'язку з `GameHub` (відносний URL + dev-проксі, нескінченний reconnect, повторний `Reconnect` після розриву, локальний таймер) та створити екран Лобі. DTO і назви дій — за [`Docs/ActionContract.md`](../ActionContract.md).

## Кроки реалізації

### Крок 2.1: Ініціалізація Angular 21, Tailwind v4 і проксі
1. Створи проєкт у `frontend/escape-room-ui` (standalone, routing, CSS): `ng new escape-room-ui --standalone --routing --style=css`. Angular 21 нові застосунки генерує zoneless — це підходить: оновлення сигналів самі планують change detection.
2. Підключи Tailwind CSS v4: `npm i -D tailwindcss @tailwindcss/postcss postcss` (або `ng add tailwindcss`), створи `.postcssrc.json`:
   ```json
   { "plugins": { "@tailwindcss/postcss": {} } }
   ```
   і додай на початок `src/styles.css` рядок `@import "tailwindcss";`. Темну святкову палітру (темно-синій/смарагдовий фон, золоті й червоні акценти) задай через CSS-змінні/`@theme`.
3. Встанови `npm i @microsoft/signalr`.
4. Створи `frontend/escape-room-ui/proxy.conf.json`:
   ```json
   {
     "/hubs": {
       "target": "http://localhost:5000",
       "secure": false,
       "ws": true,
       "changeOrigin": true
     }
   }
   ```
   і підключи його в `angular.json` → `projects.escape-room-ui.architect.serve.options.proxyConfig`. Бекенд слухає `http://localhost:5000` (Етап 1). **Адреси `http://localhost:5000` у коді клієнта бути не повинно** — тільки відносний `/hubs/game`.

### Крок 2.2: Моделі даних (`src/app/core/models/`)
1. `game.models.ts` — дзеркальні TypeScript-інтерфейси/типи до DTO з `ActionContract.md` (§4):
   - `PlayerRole = 'None' | 'Player1' | 'Player2'`, `GameStatus = 'WaitingForPlayers' | 'InProgress' | 'Won' | 'Lost'`;
   - `FeedbackSound = 'click' | 'success' | 'error' | 'victory' | 'launch'`;
   - `GarlandColor = 'Red' | 'Blue' | 'Yellow' | 'Green'`, `RibbonColor = 'Red' | 'Gold' | 'Green'`, `StickerType = 'Snowflake' | 'Star' | 'Tree'`;
   - `GiftOrder { name; weightKg; ribbonColor: RibbonColor; stickerType: StickerType }`, `LetterEntry { name; ribbonColor; stickerType }`;
   - `Room1State`, `Room2State` (`packedGiftsCount`, `isPackageSent`, `isPackageOpened`, `giftOrders`, `letterArchive`), `Room3State` (`generatorSwitches`, `engineTemp`, `engineVoltage`, `isPowerBalanced`, `enteredCoordinates`, `isCoordinatesSolved`, `player1LaunchPressed`, `player2LaunchPressed`);
   - `PlayerInfoDto { name; isConnected }`, `RoomStateDto` (з `remainingSeconds`, `elapsedSeconds`, `player1`, `player2`, `sharedNotes`, `room1..3`), `JoinResultDto`, `ActionFeedbackDto { success; message; sound: FeedbackSound | null }`.
2. `action-types.ts` — константний об'єкт `ACTIONS` з назвами всіх дій (`R1_…`, `R2_…`, `R3_…`) символ у символ як у `Puzzles/ActionTypes.cs`. Рядкові літерали в компонентах не використовуй.

### Крок 2.3: Сервіс підключення (`src/app/core/services/game-hub.service.ts`)
`GameHubService` (`providedIn: 'root'`) на Angular Signals:
1. **Сигнали:**
   - `connectionState = signal<'disconnected' | 'connecting' | 'connected' | 'reconnecting'>('disconnected')`
   - `roomState = signal<RoomStateDto | null>(null)`
   - `myRole = signal<PlayerRole>('None')`
   - `lastFeedback = signal<ActionFeedbackDto | null>(null)`
   - `errorMessage = signal<string | null>(null)`
   - `isInGame = computed(...)` — сесія є і `roomState()?.status !== 'WaitingForPlayers'`;
   - `remainingSeconds` — локальний відлік (див. п. 4), `isPartnerOnline` — `computed` з `player1/player2.isConnected`.
2. **Підключення:**
   - `new HubConnectionBuilder().withUrl('/hubs/game').withAutomaticReconnect({ nextRetryDelayInMilliseconds: ctx => Math.min(1000 * 2 ** ctx.previousRetryCount, 10000) }).build()` — політика завжди повертає число (нескінченні спроби з бекофом до 10 с).
   - `connection.on('StateUpdated', state => this.applyState(state))` і `connection.on('ActionFeedback', fb => this.lastFeedback.set(fb))`.
   - `onreconnecting` → `connectionState.set('reconnecting')`; `onreconnected` → `connectionState.set('connected')`, і **якщо в `sessionStorage` є сесія — повторно викликати `Reconnect(roomCode, playerToken)`** та застосувати результат (не вдалося — очистити сесію й показати лобі з повідомленням); `onclose` → `'disconnected'`.
   - `tryRestoreSession()`: дочекатися `connection.start()`, якщо в `sessionStorage` (`om.roomCode`, `om.playerToken`) є сесія — викликати `Reconnect`; при `success: false` очистити сесію і виставити `errorMessage` із сервера («Сесію не знайдено.»).
3. **Методи:**
   - `createRoom(playerName)` / `joinRoom(roomCode, playerName)`: `invoke`, при `success` зберегти `roomCode` + `playerToken` у `sessionStorage`, виставити `myRole`, застосувати `state`; при неуспіху — `errorMessage.set(result.error)`. Код кімнати перед відправкою нормалізується (`trim().toUpperCase()`).
   - `performAction(actionType: string, payload: unknown = {}): Promise<ActionFeedbackDto>` — `invoke('PerformAction', roomCode, token, actionType, payload)`, кладе результат у `lastFeedback` і повертає його; мережеві помилки (`try/catch`) → `{ success: false, message: 'Помилка з’єднання. Спробуйте ще раз.', sound: null }`.
   - `leaveRoom()`: очистити `sessionStorage`, скинути сигнали (`roomState`, `myRole`, `lastFeedback`), перезапустити з'єднання (`connection.stop()` → `start()`), щоб одразу можна було створити нову кімнату.
4. **Локальний таймер:** на кожному `applyState` сервіс запам'ятовує якір `{ base: state.remainingSeconds, at: performance.now(), running: state.status === 'InProgress' && state.remainingSeconds > 0 }`. Один `setInterval` (~250–1000 мс) оновлює допоміжний сигнал `tick`, а `remainingSeconds = computed(() => running ? Math.max(0, Math.round(base - (performance.now() - at) / 1000)) : base)`. Сервер щосекундних подій не надсилає. Для `Won`/`Lost` використовується заморожене значення з DTO, витрачений час — з `elapsedSeconds`.

### Крок 2.4: Компонент Лобі (`src/app/features/lobby/lobby.component.ts`)
1. **Форма входу** (коли `roomState() === null`):
   - поле «Ваше ім'я» (обов'язкове, 2–20 символів, підказка про помилку — з сервера або локально);
   - вкладка «Створити нову гру» → кнопка створення;
   - вкладка «Приєднатися до партнера» → поле коду (4 латинські літери, автоматичний `uppercase`, `maxlength=4`) + кнопка входу; якщо в URL є `?room=ABCD` — підставити код і відкрити цю вкладку;
   - червоний банер `errorMessage()`; кнопки заблоковані, поки `connectionState() !== 'connected'`.
2. **Кімната очікування** (`roomState()?.status === 'WaitingForPlayers'`):
   - великий код кімнати + кнопка «Скопіювати код» (буфер обміну, візуальне підтвердження «Скопійовано!»);
   - анімований індикатор «Очікуємо підключення другого гравця…»;
   - кнопка «Скасувати / Вийти» → `leaveRoom()`. (Окремої серверної дії «вийти» немає; кімната-очікування прибереться воркером за TTL.)

### Крок 2.5: Роутинг і заглушка ігрового екрана (`app.component.ts`, `app.routes.ts`)
- `AppComponent` при старті викликає `gameHub.tryRestoreSession()` (через `inject(GameHubService)`).
- Якщо `roomState()?.status` — `InProgress`, `Won` або `Lost`, показуй тимчасовий ігровий екран: ім'я та онлайн-статус партнера, роль, локальний таймер `MM:SS` із `remainingSeconds()`.
- Поки `connectionState()` — `'reconnecting'`, показуй оверлей «З'єднання втрачено. Перепідключаємось…».

## Критерій перевірки
1. `npx ng build` проходить без помилок.
2. Запустити бекенд (`dotnet run`, порт 5000) і фронтенд (`ng serve`), відкрити два вікна (звичайне та інкогніто): створити кімнату в першому, зайти за кодом у другому — обидва переходять на ігровий екран, бачать імена одне одного, таймер іде локально й синхронно.
3. F5 в обох вікнах повертає в кімнату без втрати стану; повторний вхід третім вікном за тим самим кодом відхиляється («Кімната вже заповнена.» / «Гра в цій кімнаті вже почалася.»).
