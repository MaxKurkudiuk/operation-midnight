# Операція: Північ (Operation: Midnight) — План розробки

Кооперативна 2D Point & Click веб-квест кімната для 2 гравців (2 комп'ютери), побудована на стеку **.NET 10 + SignalR** (backend) та **Angular 21 + Tailwind CSS v4** (frontend).

> Детальний протокол (хаб, події, DTO, дії, payload, тексти фідбеку, константи) — у [`Docs/ActionContract.md`](./ActionContract.md). Він є єдиним джерелом істини; цей план і етапи посилаються на нього.

---

## 1. Загальна концепція та геймдизайн

* **Формат:** Асиметричний кооперативний квест у реальному часі (2 гравці в різних приміщеннях спілкуються голосом у Discord/Telegram та обмінюються підказками).
* **Сеттинг:** Засніжена резиденція та майстерня Санти за 30 хвилин до опівночі.
* **Тривалість сесії:** 30 хвилин (спільний зворотний відлік, конфіг `Game:RoundMinutes`).
* **Структура гри:** 3 послідовні кімнати (перехід у наступну кімнату відбувається синхронно для обох гравців після вирішення фінальної загадки поточної локації).

### Сюжетна мапа кімнат та ролей

| Кімната | Екран Гравця 1 (`Player1`) | Екран Гравця 2 (`Player2`) | Механіка взаємодії |
| :--- | :--- | :--- | :--- |
| **1. Вітальня** | Ялинка з гірляндою, камін із шухлядою, настінний годинник. | Комора ельфів: дошка з дитячими малюнками, старе радіо. | 1) Гравець 2 диктує порядок кольорів із малюнка → Гравець 1 вмикає гірлянду → відкривається шухляда з частотою.<br>2) Гравець 2 налаштовує радіо на 104.5 → отримує час 03:45 → Гравець 1 виставляє стрілки годинника → перехід до Кімнати 2. |
| **2. Майстерня** | Пульт конвеєра подарунків, пакувальна машина, труба пневмопошти, двері гаража з кодовим замком. | Архів листів дітей, приймач пневмопошти. | 1) Гравець 1 називає ім'я дитини та вагу коробки → Гравець 2 знаходить у каталозі бант і наліпку → Гравець 1 пакує 3 подарунки.<br>2) Гравець 1 відправляє капсулу пневмопоштою → Гравець 2 відкриває її й знаходить код 2027 → Гравець 1 вводить код → перехід до Кімнати 3. |
| **3. Гараж / Диспетчерська** | Кабіна санчат: панель приладів (температура/напруга), навігатор маршруту, кнопка «ПУСК». | Метеостанція: генератор (4 тумблери), радар, кнопка «ПУСК». | 1) Гравець 2 перемикає тумблери, балансуючи температуру та напругу до зеленої зони.<br>2) Гравець 2 диктує код маршруту з радара → Гравець 1 вводить його в навігатор.<br>3) Обидва одночасно (вікно 3 с) натискають «ПУСК». |

---

## 2. Технологічний стек та архітектурні рішення

| Шар | Технологія | Особливості реалізації |
| :--- | :--- | :--- |
| **Backend** | .NET 10 Web API + SignalR | Без БД (In-Memory). Стан кімнат — `ConcurrentDictionary<string, GameRoom>`. |
| **Real-time** | ASP.NET Core SignalR | Один хаб `GameHub` (`/hubs/game`). Сервер — єдине джерело істини (Server-Authoritative). |
| **Frontend** | Angular 21 | Standalone components, Signals (`signal`, `computed`), `OnPush`, `inject()`, zoneless. Без зовнішніх ігрових рушіїв. |
| **Styling** | Tailwind CSS v4 | Адаптивна сцена 16:9 (`aspect-video`), відсоткове позиціонування інтерактивних зон (`hotspots`), модальні вікна. |
| **Графіка** | Статичні 2D-ілюстрації (WebP) | 6 фонових сцен (3 кімнати × 2 ролі), **рівно 16:9** + SVG/CSS інтерактивні елементи поверх фону. |
| **Звук** | Web Audio API | Без зовнішніх бібліотек і аудіофайлів; звук керується полем `sound` у `ActionFeedbackDto`. |

### Ключові архітектурні правила (для AI-агентів)

1. **Server-Authoritative + гейти:** клієнт лише відправляє дію (`PerformAction`), сервер валідує її (роль, передумови, значення), змінює стан і розсилає `StateUpdated`. Обов'язкові гейти: годинник ← `isRadioSolved`; двері гаража ← `isPackageOpened`; координати ← `isPowerBalanced`; «ПУСК» ← `isPowerBalanced && isCoordinatesSolved`.
2. **Фідбек:** `PerformAction` повертає `ActionFeedbackDto` ініціатору. Подія `ActionFeedback` надсилається лише партнеру (`GroupExcept` ініціатора) у випадках розсинхрону/першого натискання «ПУСК». Окремого `PlayerConnectionChanged` немає — онлайн-статус є в `RoomStateDto`.
3. **Потокобезпека:** зміна стану + snapshot `RoomStateDto` (копія колекцій) — під `lock (room.SyncLock)`. Broadcast і серіалізація — тільки після виходу з lock.
4. **Адаптивні координати (Responsive Hotspots):** клікабельні зони задаються у відсотках (`x`, `y`, `width`, `height` від 0 до 100) всередині контейнера 16:9 (ширина обмежується і шириною, і висотою: `width: min(100%, calc((100vh - 4rem) * 16 / 9))`). Фони — рівно 16:9, `object-cover` не обрізає.
5. **Захист від розриву з'єднання (Reconnect):** при створенні/вході клієнт отримує `playerToken` (зберігається в `sessionStorage`). Автоперепідключення — нескінченні спроби з бекофом; на `onreconnected` клієнт **повторно** викликає `Reconnect(roomCode, playerToken)` (SignalR-групи втрачаються при розриві). Сервер позначає гравця офлайн лише якщо `ConnectionId` збігається.
6. **Таймер:** `GameTimerWorker` раз на ~500 мс перевіряє `EndsAtUtc` і переводить кімнату в `Lost` (з `FinishedAtUtc`), раз на 5 хв чистить кімнати, старші за `Game:RoomTtlHours`. Щосекундних broadcast немає — клієнт рахує таймер локально. Після `Won`/`Lost` час заморожується: витрачений час = `elapsedSeconds`.
7. **Ізоляція етапів:** кожен файл — до 150–250 рядків. Логіка загадок — у `Room1PuzzleHandler`, `Room2PuzzleHandler`, `Room3PuzzleHandler` (чисті синхронні хендлери). Константи й тексти — за `ActionContract.md`.
8. **Конфіг і dev-інструменти:** `GameOptions` (`Game:RoundMinutes`, `Game:LaunchWindowSeconds`, `Game:RoomTtlHours`), dev-методи хабу `DevSetRoom`/`DevSetRemaining` лише в `Development`, режим `?debug=true` для калібрування хотспотів.
9. **Тести:** обов'язковий xUnit-проєкт `backend/OperationMidnight.Api.Tests` (хендлери, `RoomManager`, проєкція стану).

---

## 3. Структура проєкту

```text
OperationMidnight/
├── README.md                        # Огляд проєкту, швидкий старт, документація
├── AGENTS.md                        # Інструкції та конвенції для AI-агентів
├── docker-compose.yml               # api + web (Nginx)
├── Docs/
│   ├── EscapeRoom_Development_Plan.md
│   ├── ActionContract.md            # Єдине джерело істини протоколу
│   ├── Stages/                      # Покрокові інструкції для кожного етапу
│   │   ├── Stage-01-Backend-Core.md
│   │   ├── Stage-02-Frontend-Lobby.md
│   │   ├── Stage-03-Scene-Engine.md
│   │   ├── Stage-04-Room1-LivingRoom.md
│   │   ├── Stage-05-Room2-Workshop.md
│   │   ├── Stage-06-Room3-Garage.md
│   │   └── Stage-07-Polish-Sound-Assets.md
├── backend/
│   ├── OperationMidnight.Api/
│   │   ├── Program.cs               # CORS (з конфігу), SignalR, DI, GameOptions, HostedService
│   │   ├── appsettings.json         # Game:RoundMinutes / LaunchWindowSeconds / RoomTtlHours, Cors:AllowedOrigins
│   │   ├── Dockerfile
│   │   ├── Hubs/
│   │   │   └── GameHub.cs           # CreateRoom, JoinRoom, Reconnect, PerformAction, Dev-методи
│   │   ├── Models/
│   │   │   ├── Enums.cs             # PlayerRole, GameStatus
│   │   │   ├── PuzzleStates.cs      # Room1State, Room2State (+ GiftOrder, LetterEntry), Room3State
│   │   │   ├── GameRoom.cs          # Стан сесії + PlayerInfo
│   │   │   └── Dtos.cs              # JoinResultDto, ActionFeedbackDto, RoomStateDto, PlayerInfoDto
│   │   ├── Services/
│   │   │   ├── GameOptions.cs       # Конфіг гри
│   │   │   ├── IRoomManager.cs
│   │   │   ├── RoomManager.cs       # Життєвий цикл кімнат, коди, токени, reconnect/disconnect
│   │   │   ├── RoomStateProjector.cs# GameRoom → RoomStateDto (копія колекцій, remaining/elapsed)
│   │   │   └── GameTimerWorker.cs   # Lost по EndsAtUtc, очищення кімнат
│   │   └── Puzzles/
│   │       ├── IPuzzleHandler.cs    # IPuzzleHandler + PuzzleResult
│   │       ├── ActionTypes.cs       # Константи actionType
│   │       ├── GameRules.cs         # Еталони, замовлення, каталог листів, ефекти тумблерів
│   │       ├── Room1PuzzleHandler.cs
│   │       ├── Room2PuzzleHandler.cs
│   │       └── Room3PuzzleHandler.cs
│   └── OperationMidnight.Api.Tests/ # xUnit: Room1/2/3 handlers, RoomManager, RoomStateProjector
└── frontend/
    └── escape-room-ui/
        ├── proxy.conf.json          # /hubs → http://localhost:5000 (ws: true)
        ├── Dockerfile
        ├── nginx.conf               # SPA fallback + проксування /hubs/ з WebSocket
        ├── public/assets/rooms/     # 6 фонів 16:9 (.webp)
        └── src/app/
            ├── core/
            │   ├── models/
            │   │   ├── game.models.ts       # Дзеркальні TS-інтерфейси DTO
            │   │   ├── action-types.ts      # Назви дій (дзеркало ActionTypes.cs)
            │   │   └── hotspot.models.ts
            │   └── services/
            │       ├── game-hub.service.ts  # SignalR + Signals, локальний таймер, reconnect
            │       └── sound.service.ts     # Web Audio API, Mute
            ├── features/
            │   ├── lobby/                   # Створення / вхід за кодом (+ ?room=ABCD)
            │   └── game/
            │       ├── config/rooms.config.ts   # Фони, назви, Hotspot[] для (room, role)
            │       ├── components/
            │       │   ├── room-stage/      # 16:9 контейнер + хотспоти + ?debug=true
            │       │   ├── hud-bar/         # Таймер, партнер, нотатки, mute, вихід
            │       │   ├── puzzle-modal-wrapper/
            │       │   ├── feedback-toast/
            │       │   └── game-over-screen/
            │       └── puzzles/
            │           ├── room1/
            │           ├── room2/
            │           └── room3/
```

---

## 4. Контракт взаємодії SignalR (`GameHub`) — коротко

Повні таблиці, поля DTO, тексти повідомлень і константи — у [`Docs/ActionContract.md`](./ActionContract.md).

### Методи (Client → Server)
* `CreateRoom(playerName: string)` → `JoinResultDto` (`{ success, error, roomCode, playerToken, role, state }`).
* `JoinRoom(roomCode: string, playerName: string)` → `JoinResultDto` (займає місце `Player2`, стартує таймер, статус `InProgress`).
* `Reconnect(roomCode: string, playerToken: string)` → `JoinResultDto` (відновлює `ConnectionId` і групу, працює для будь-якого статусу).
* `PerformAction(roomCode: string, playerToken: string, actionType: string, payload: JsonElement)` → `Task<ActionFeedbackDto>` — **повертає фідбек ініціатору**.
* `DevSetRoom(roomCode, playerToken, roomIndex)` / `DevSetRemaining(roomCode, playerToken, seconds)` → `ActionFeedbackDto` (лише `Development`).

### Події (Server → Client)
* `StateUpdated(RoomStateDto state)` — повний актуальний стан кімнати всій групі `roomCode` після кожної зміни (`JoinRoom`, `Reconnect`, `PerformAction`, дисконект, `Lost`, dev-методи).
* `ActionFeedback(ActionFeedbackDto feedback)` — **лише партнеру** (`GroupExcept` ініціатора), лише для сценаріїв «ПУСК»: «Партнер натиснув ПУСК! Тисни зараз!» та розсинхрон.

### Дії за кімнатами (повні payload/тексти — у контракті)
* **Кімната 1:** `R1_PRESS_GARLAND_COLOR` (P1), `R1_RESET_GARLAND` (P1), `R1_TUNE_RADIO` (P2), `R1_SET_CLOCK` (P1, гейт `isRadioSolved`).
* **Кімната 2:** `R2_PACK_GIFT` (P1), `R2_SEND_TUBE` (P1), `R2_OPEN_PACKAGE` (P2), `R2_UNLOCK_GARAGE` (P1, гейт `isPackageOpened`).
* **Кімната 3:** `R3_TOGGLE_SWITCH` (P2), `R3_SET_COORDINATES` (P1, гейт `isPowerBalanced`), `R3_PRESS_LAUNCH` (обидва, гейт `isPowerBalanced && isCoordinatesSolved`, вікно `LaunchWindowSeconds`).

---

## 5. Поетапний план реалізації

### Етап 1. Backend: Каркас SignalR, кімнати, проєкція стану, таймер і тести
* Ініціалізація `.NET 10 Web API` (`http://localhost:5000`), CORS з конфігу, SignalR з `CamelCase` + `JsonStringEnumConverter`, `GameOptions`.
* `GameRoom` (+`PlayerInfo`), `Room1/2/3State`, `RoomManager` (код з 4 літер без `I`/`O`, токени, `CreateRoom`/`JoinRoom`/`Reconnect`/`HandleDisconnect`, `RemoveExpiredRooms`), `RoomStateProjector` (snapshot + `remainingSeconds`/`elapsedSeconds`).
* `GameHub` (`CreateRoom`, `JoinRoom`, `Reconnect`, `PerformAction`-каркас, `DevSetRoom`, `DevSetRemaining`), `GameTimerWorker` (лише `Lost` по `EndsAtUtc` + очищення, без щосекундних broadcast).
* xUnit-проєкт `backend/OperationMidnight.Api.Tests` (менеджер, проєкція, дисконект/reconnect, таймер).
* **Критерій готовності:** `dotnet build` без попереджень, `dotnet test` зелений; через тестовий клієнт (або після Етапу 2) кімната створюється, другий гравець приєднується, статус стає `InProgress`, `remainingSeconds` рахується від `EndsAtUtc`.

### Етап 2. Frontend: Каркас Angular 21, SignalR-сервіс, Лобі
* Angular 21 + Tailwind CSS v4 (`tailwindcss` + `@tailwindcss/postcss` + `.postcssrc.json`, `@import "tailwindcss";`), `@microsoft/signalr`, `proxy.conf.json` для `/hubs`.
* `GameHubService` на Signals: підключення до відносного `/hubs/game`, нескінченний reconnect з бекофом, `onreconnected` → повторний `Reconnect`, локальний таймер (`remainingSeconds` + `performance.now()`), `performAction` → `lastFeedback`.
* Лобі: ім'я (2–20), створення кімнати, вхід за 4-літерним кодом (uppercase, автозаповнення з `?room=CODE`), банер помилок, очікування з копіюванням коду, вихід.
* **Критерій готовності:** `npx ng build` без помилок; два браузери (звичайне вікно + інкогніто) створюють/приєднуються до кімнати, бачать імена й статус партнера, синхронний таймер; F5 не вибиває з кімнати.

### Етап 3. Ігровий рушій сцени (Hotspots), HUD та модальна система
* `hotspot.models.ts` + `rooms.config.ts` (фон, назва, `Hotspot[]` з `modalType` для кожної пари `(room, role)`); режим `?debug=true` (червоні рамки + id/координати) одразу в `RoomStageComponent`.
* `HudBar`: кімната/роль, таймер `MM:SS` з локального сигналу (пульс < 5 хв), статус партнера, спільні нотатки, вихід (з підтвердженням).
* `RoomStage`: контейнер `width: min(100%, calc((100vh - 4rem) * 16 / 9)); aspect-ratio: 16 / 9`, фон `object-cover` (16:9), прозорі кнопки-хотспоти з `%`-позиціонуванням, `aria-label`, hover/focus-ring, галочка для вирішених зон (стан із `RoomStateDto`).
* `PuzzleModalWrapperComponent` (backdrop, Esc, фокус-пастка), `FeedbackToastComponent` (ефект на `lastFeedback`, 3 с, новий фідбек перезапускає таймер), `GameContainerComponent` (`activeModal`, `@switch` модалок).
* **Критерій готовності:** `npx ng build`; сцена 16:9 адаптивна, хотспоти не з'їжджають при зміні розміру вікна, таймер іде локально, модалка відкривається/закривається мишею та Esc, тост показується.

### Етап 4. Кімната 1: «Вітальня та Комора ельфів»
* Backend: `IPuzzleHandler`/`PuzzleResult`, `ActionTypes`, `GameRules`, `Room1PuzzleHandler` (гірлянда з скиданням при хибному 5-му кліку, радіо 104.5 з нотаткою, годинник 03:45 з гейтом `isRadioSolved` і переходом на `CurrentRoomIndex = 2`), тести хендлера.
* Frontend: `GarlandModalComponent` (5 індикаторів + 4 кольори + «Скинути»), `DrawerModalComponent` (`!isDrawerOpen` — підказка про замок; відкрита — частота `104.5 FM`), `ClockModalComponent` (години `00..23`, хвилини `00/15/30/45`, надсилає `{hour, minute}`), `ElfBoardModalComponent` (малюнок 1..5: Червона, Синя, Жовта, Зелена, Червона), `RadioModalComponent` (±0.5 в діапазоні 88.0–108.0, показ `03:45` при `isRadioSolved`).
* **Критерій готовності:** `dotnet test` і `ng build`; з двох вікон кімната проходиться ланцюжком «Малюнок → Гірлянда → Шухляда → Радіо → Годинник», обидва синхронно переходять у Кімнату 2; спроба виставити годинник до радіо відхиляється сервером.

### Етап 5. Кімната 2: «Майстерня іграшок»
* Backend: `GameRules` з `GiftOrders` (3 замовлення) і `LetterArchive` (8 записів), `Room2PuzzleHandler`: `R2_PACK_GIFT` (валідація значень, захист від 4-го пакування), `R2_SEND_TUBE` (лише після 3 подарунків), `R2_OPEN_PACKAGE` (нотатка з кодом 2027), `R2_UNLOCK_GARAGE` (гейт `isPackageOpened`, код 2027 → `CurrentRoomIndex = 3`), тести хендлера.
* Frontend: `ConveyorModalComponent` (поточна коробка з `giftOrders[packedGiftsCount]`, прогрес `X/3`, вибір банта/наліпки, «Запакувати»), `PneumaticSendModalComponent`, `GarageDoorModalComponent` (клавіатура 0–9, код), `LetterArchiveModalComponent` (пошук по `letterArchive`), `PneumaticReceiveModalComponent` (очікування / «Відкрити капсулу» / перфокарта 2027).
* **Критерій готовності:** `dotnet test` і `ng build`; з двох вікон: пакування 3 подарунків → відправка капсули → відкриття P2 → введення 2027 P1 → синхронний перехід у Кімнату 3; спроба ввести код до відкриття капсули відхиляється.

### Етап 6. Кімната 3: «Диспетчерська санчат» та Фінал
* Backend: `Room3PuzzleHandler`: `R3_TOGGLE_SWITCH` (перерахунок з нуля: `0: +35/+60`, `1: +25/+40`, `2: +15/+30`, `3: −10/+20`; єдина валідна комбінація — тумблери 1, 2, 4 = 70 °C / 230 V), `R3_SET_COORDINATES` (гейт `isPowerBalanced`, нормалізація `NP-90-24`), `R3_PRESS_LAUNCH` (гейт `isPowerBalanced && isCoordinatesSolved`, вікно `LaunchWindowSeconds`, перезапис власного часу, `Won` + `FinishedAtUtc`, скидання при розсинхроні, `Partner`-фідбек у `PuzzleResult`). Тести: матриця всіх 16 комбінацій (рівно одна валідна), межі вікна `<= 3.0` / `> 3.0`, гейти, партнерські події.
* Frontend: `SleighDashboardModalComponent` (шкали температури/напруги із зеленими зонами, навігатор `{code}`), `GeneratorModalComponent` (4 тумблери зі стану), `WeatherRadarModalComponent` (без живлення — заглушка; з живленням — `NP-90-24`), `LaunchModalComponent` (кнопка активна лише за обох умов, індикатор «партнер натиснув» із `player1LaunchPressed`/`player2LaunchPressed`, підказка «1 — 2 — 3»), `GameOverScreenComponent`: `Won` — час із `elapsedSeconds`, `Lost` — «Куранти пробили північ, санчата не встигли злетіти»; кнопки ведуть у лобі через `leaveRoom()`.
* **Критерій готовності:** `dotnet test` і `dotnet build`, `ng build`; повне проходження гри у двох вікнах; перевірено `Won`, `Lost` (через `DevSetRemaining` або конфіг), розсинхрон «ПУСК» і повторну спробу.

### Етап 7. Візуальні асети, звук, калібрування та Docker-деплой
* 6 фонових ілюстрацій **рівно 16:9** (1920×1080, збережені як `.webp` у `frontend/escape-room-ui/public/assets/rooms/`), єдиний стиль; калібрування хотспотів через `?debug=true` (режим уже є з Етапу 3).
* `SoundService` (Web Audio API): `playClick/playSuccess/playError/playVictory/playLaunch`, мапінг із `feedback.sound`, `muted` signal у `localStorage`, `AudioContext.resume()` на першому жесті; кнопка Mute в `HudBar`.
* Docker: `backend/.../Dockerfile` (`mcr.microsoft.com/dotnet/sdk:10.0` → `mcr.microsoft.com/dotnet/aspnet:10.0`, `ASPNETCORE_HTTP_PORTS=8080`), `frontend/.../Dockerfile` (Node build → `nginx:alpine`), `nginx.conf` (SPA fallback + `/hubs/` з `Upgrade`/`Connection`, `proxy_buffering off`, `proxy_read_timeout 3600s`), `.dockerignore`, `docker-compose.yml` (`api` + `web` на `8080:80`). Для гри через інтернет — HTTPS/WSS (тунель або сертифікат).
* **Критерій готовності:** `docker compose up --build`, з двох пристроїв у мережі (або через HTTPS-тунель) квест проходиться повністю зі звуком та ілюстраціями, хотспоти точно збігаються з намальованими об'єктами.
