# Етап 2 — промпти виконання (частини A, B, C)

Готові промпти для реалізації Етапу 2 (Frontend: Angular 21 + SignalR-сервіс + Лобі) за планом [`Stage-02-Frontend-Lobby.md`](./Stage-02-Frontend-Lobby.md). Протокол — [`../ActionContract.md`](../ActionContract.md); стан бекенду Етапу 1 — [`Stage-01-Status.md`](./Stage-01-Status.md).

## Як користуватись

- Частини виконуються **послідовно, у різних сесіях**: спочатку A, потім B, потім C. Не виконуй кілька частин за одну сесію.
- У новій сесії почни з короткого промпта:
  - **Частина A:** `Прочитай Docs/Stages/Stage-02-Prompts.md (секція «Частина A») і виконай її. Всі документи з її переліку прочитай сам.`
  - **Частина B:** `Прочитай Docs/Stages/Stage-02-Prompts.md (секція «Частина B») і виконай її. Частину A вважай уже виконаною — звір фактичний стан репозиторія.`
  - **Частина C:** `Прочитай Docs/Stages/Stage-02-Prompts.md (секція «Частина C») і виконай її. Частини A і B уже виконані — звір фактичний стан репозиторія.`
- Перед початком кожної частини звір фактичний стан репозиторія (`git log`, наявність файлів попередніх частин).
- Коміти — за правилом AGENTS.md (≤ 10 файлів; виняток для скафолдингу `ng new` — див. частину A).
- Після частини C створюється `Docs/Stages/Stage-02-Status.md` (за патерном `Stage-01-Status.md`).

---

## Частина A — Фундамент (Angular 21 + Tailwind v4 + проксі + моделі)

> Виконуй лише цю частину. Частини B і C — у наступних сесіях.

Ти реалізуєш Етап 2 (частина A: фронтенд-фундамент) проєкту «Операція: Північ» (Operation: Midnight) у поточному репозиторії. Бекенд Етапу 1 уже готовий і протестований. Сервіс SignalR і UI — наступні частини (B, C); зараз тільки фундамент.

**СПОЧАТКУ ПРОЧИТАЙ** (інструментами, не вставляй у чат):

- `AGENTS.md` — конвенції (frontend-правила; правило Git: коміт ≤ 10 файлів, крім скафолдингу — див. «Процес»);
- `Docs/ActionContract.md` — §4 (DTO), §5–§6 (назви дій і константи);
- `Docs/Stages/Stage-02-Frontend-Lobby.md` — кроки 2.1 і 2.2;
- `Docs/EscapeRoom_Development_Plan.md` — §2–4;
- `Docs/Stages/Stage-01-Status.md` — розділ 4 (нотатки для Етапу 2).

**ЗАВДАННЯ** — створити проєкт `frontend/escape-room-ui`:

1. Перевір `node -v` (Angular 21 вимагає Node 20.19+/22.12+/24+). Створюй проєкт ТІЛЬКИ через локальний CLI заданої версії (у папці `frontend/`):

   ```powershell
   npx -y @angular/cli@21 version
   npx -y @angular/cli@21 new escape-room-ui --routing --style=css --ssr=false --skip-git --skip-tests --defaults
   ```

   Якщо якийсь прапорець невідомий — глянь `npx -y @angular/cli@21 new --help`; якщо CLI пропонує AI-config — вимкни. Якщо CLI згенерував всередині проєкту власний `AGENTS.md` — видали його (керує кореневий). НЕ перейменовуй згенеровані файли (`app.ts`/клас `App` чи `app.component.ts` — як дав CLI); у звіті вкажи фактичні назви — частини B і C спертимуться на них.
2. Tailwind CSS v4: `npm i -D tailwindcss @tailwindcss/postcss postcss`; `.postcssrc.json` — у корені `frontend/escape-room-ui`: `{ "plugins": { "@tailwindcss/postcss": {} } }`; на початок `src/styles.css` — `@import "tailwindcss";`. **ЗАБОРОНЕНО:** створювати `tailwind.config.js` і писати `@tailwind base/components/utilities` — це синтаксис v3. Темну святкову палітру (темно-синій/смарагдовий фон, золоті й червоні акценти) задай через CSS-змінні в `@theme`. Щоб перевірка `dist`-CSS (ПЕРЕВІРКА, п. 2) мала зміст, використай кілька утилітарних класів (напр. `flex`, `bg-…` з палітри) у стартовому шаблоні.
3. `npm i @microsoft/signalr` (знадобиться в частині B).
4. `proxy.conf.json`: `/hubs` → `http://localhost:5000` (secure: false, ws: true, changeOrigin: true); підключити в `angular.json` → `projects.escape-room-ui.architect.serve.options.proxyConfig`.
5. `src/app/core/models/game.models.ts` — дзеркальні TypeScript-типи до DTO з `ActionContract.md` §4: union-типи `PlayerRole`, `GameStatus`, `FeedbackSound`, `GarlandColor`, `RibbonColor`, `StickerType`; `GiftOrder`, `LetterEntry`; `Room1State`, `Room2State`, `Room3State`; `PlayerInfoDto`, `RoomStateDto`, `JoinResultDto`, `ActionFeedbackDto`. Точно за переліком Stage-02 крок 2.2.
6. `src/app/core/models/action-types.ts` — константний об'єкт `ACTIONS` з усіма 11 назвами дій з `ActionContract.md` §5 (`R1_PRESS_GARLAND_COLOR`, `R1_RESET_GARLAND`, `R1_TUNE_RADIO`, `R1_SET_CLOCK`, `R2_PACK_GIFT`, `R2_SEND_TUBE`, `R2_OPEN_PACKAGE`, `R2_UNLOCK_GARAGE`, `R3_TOGGLE_SWITCH`, `R3_SET_COORDINATES`, `R3_PRESS_LAUNCH`). Увага: `Puzzles/ActionTypes.cs` ще НЕ існує (з'явиться на Етапі 4) — зараз джерело назв лише контракт §5; додай коментар, що Етап 4 звірить символ у символ.
7. Доповни кореневий `.gitignore` записами `dist/` та `.angular/`.

**ОБОВ'ЯЗКОВІ ВИМОГИ:**

- Адреса `http://localhost:5000` у вихідному коді `src` заборонена — тільки відносний `/hubs/game` (у частині B); `localhost:5000` лише в `proxy.conf.json`.
- Моделі — точні дзеркала DTO (camelCase); жодних зайвих npm-пакетів окрім вказаних.
- Коментарі/тексти — українською.

**ПЕРЕВІРКА:**

1. `cd frontend/escape-room-ui; npx ng build` — без помилок.
2. Переконайся, що в `dist/escape-room-ui/browser/*.css` реально є Tailwind-класи (`.flex`/`.bg-…`), а не порожній файл.
3. Дим-тест проксі: запусти у фоні бекенд (`dotnet run --project backend/OperationMidnight.Api`, порт 5000) і `npx ng serve` (порт 4200); виконай `POST http://localhost:4200/hubs/game/negotiate?negotiateVersion=1` — очікуй JSON із `connectionToken`/`connectionId` (це доводить, що проксі `/hubs` → 5000 працює); зупини обидва процеси.

**ПРОЦЕС:**

1. Коротко випиши план файлів.
2. Реалізуй; після кожного логічного кроку запускай `ng build`.
3. Коміти: скафолдинг `ng new` (~30 згенерованих файлів) дозволено оформити ОДНИМ комітом — це виняток із правила ≤ 10 файлів (згенерований код, а не ручна робота); усі подальші зміни (Tailwind, проксі, моделі, `.gitignore`) — окремими комітами ≤ 10 файлів. Приклади: `chore(frontend): scaffold Angular 21 project`, `feat(frontend): stage 2A — Tailwind v4, proxy, DTO models`. Пуш не роби.
4. Короткий звіт: що створено (фактичні назви згенерованих файлів), результати перевірок 1–3, будь-які відхилення від Stage-02.

Якщо виявиш суперечність у документації — не вигадуй, зупинись і напиши питання.

---

## Частина B — GameHubService (SignalR + Signals + сесія + таймер)

> Виконуй лише цю частину. Частину A вважай уже виконаною; частину C — у наступних сесіях.

Ти реалізуєш Етап 2 (частина B) проєкту «Операція: Північ». Фундамент частини A (Angular 21, Tailwind v4, проксі, `game.models.ts` / `action-types.ts`) уже в репозиторії — фактичні назви згенерованих файлів див. у коді. Завдання — повноцінний SignalR-сервіс на Angular Signals. UI не будуй.

**СПОЧАТКУ ПРОЧИТАЙ** (інструментами, не вставляй у чат):

- `AGENTS.md` — frontend-конвенції (OnPush, Signals, `inject()`) і правило Git (коміт ≤ 10 файлів);
- `Docs/ActionContract.md` — §1, §2, §3 (події), §4 (DTO), §7 (обов'язки клієнта);
- `Docs/Stages/Stage-02-Frontend-Lobby.md` — крок 2.3 (основне) і 2.5 (частина про AppComponent);
- `Docs/Stages/Stage-01-Status.md` — розділ 4 (нюанси бекенду: `StateUpdated` НЕ надсилається для `WaitingForPlayers`/завершеної гри; enum-и рядками; camelCase; `Reconnect` працює для будь-якого статусу).

**СТВОРИ/ЗМІНИ:**

1. `src/app/core/services/game-hub.service.ts` — `GameHubService` (`providedIn: 'root'`) РІВНО за Stage-02 крок 2.3:
   - сигнали: `connectionState` ('disconnected'|'connecting'|'connected'|'reconnecting'), `roomState`, `myRole`, `lastFeedback`, `errorMessage`; computed: `isInGame` (сесія є і `status !== 'WaitingForPlayers'`), `remainingSeconds` (локальний відлік — див. п. 4), `isPartnerOnline`;
   - підключення: `HubConnectionBuilder().withUrl('/hubs/game')` (ЖОДНОГО localhost у коді) і НЕСКІНЧЕННИЙ reconnect з бекофом — ТІЛЬКИ такий callback (не масив `retryDelays` із кінцевою кількістю спроб):

     ```ts
     withAutomaticReconnect({
       nextRetryDelayInMilliseconds: ctx => Math.min(1000 * 2 ** ctx.previousRetryCount, 10000),
     })
     ```

   - події: `StateUpdated` → `applyState`; `ActionFeedback` → `lastFeedback`; `onreconnecting` → `'reconnecting'`; `onreconnected` → `'connected'` і, якщо в `sessionStorage` є сесія, повторний `Reconnect(roomCode, playerToken)`; `onclose` → `'disconnected'`;
   - `tryRestoreSession()`: після `connection.start()` відновити сесію з `sessionStorage` (ключі `om.roomCode`, `om.playerToken`). ШЛЯХ НЕВДАЧІ: `Reconnect` → `success:false` → очистити `sessionStorage`, `roomState=null`, `myRole='None'`, `errorMessage.set(result.error)`. Якщо `connection.start()` впав — `errorMessage.set('Не вдалося підключитися до сервера. Перевірте, чи запущено бекенд.')`;
   - методи:
     - `createRoom(playerName)` / `joinRoom(roomCode, playerName)` — нормалізація коду `trim().toUpperCase()`; при `success` зберегти сесію, виставити `myRole`, застосувати `state`, `errorMessage.set(null)`; при неуспіху `errorMessage.set(result.error)`;
     - `performAction(actionType, payload = {})` — `invoke('PerformAction', roomCode, token, actionType, payload)`, результат у `lastFeedback` і `return`; МЕРЕЖЕВА помилка (`try/catch`) → об'єкт `{ success: false, message: 'Помилка з’єднання. Спробуйте ще раз.', sound: null }` теж кладеться в `lastFeedback` і повертається. УВАГА: апостроф у тексті — канонічний `’` (U+2019), не ASCII `'` (він зламає single-quoted TS-рядок);
     - `leaveRoom()` — очистити `sessionStorage`, скинути сигнали (`roomState`, `myRole`, `lastFeedback`), `connection.stop()` → `start()`;
   - ЛОКАЛЬНИЙ ТАЙЕР — обов'язковий патерн. `performance.now()` НЕ реактивний, тому `computed` ЗОБОВ'ЯЗКОВО має прочитати сигнал `tick`, інакше таймер «замерзне»:

     ```ts
     private readonly anchor = signal({ base: 0, at: 0, running: false });
     private readonly tick = signal(0);

     readonly remainingSeconds = computed(() => {
       this.tick(); // ОБОВ'ЯЗКОВО: без цього computed не перерахується
       const a = this.anchor();
       if (!a.running) return a.base;
       return Math.max(0, Math.round(a.base - (performance.now() - a.at) / 1000));
     });
     ```

     У `applyState`: `anchor.set({ base: state.remainingSeconds, at: performance.now(), running: state.status === 'InProgress' && state.remainingSeconds > 0 })`. ОДИН `setInterval` (~500 мс) робить `tick.update(n => n + 1)` ЛИШЕ коли `anchor().running`. Для `Won`/`Lost` використовується заморожене значення з DTO.

2. AppComponent (фактична назва — як згенерував CLI у частині A) — `inject(GameHubService)`, `tryRestoreSession()` при старті; ТИМЧАСОВИЙ шаблон, що показує `connectionState`, `roomState()?.roomCode`, `remainingSeconds()` у MM:SS і `lastFeedback()?.message` (з коментарем «temporary — замінюється у частині C»).

**ОБОВ'ЯЗКОВІ ВИМОГИ:**

- Тільки standalone + OnPush + Signals; без RxJS `BehaviorSubject` там, де достатньо сигналів.
- Жодних абсолютних URL у `src` — тільки `'/hubs/game'`.
- Тости та звук НЕ будувати (Етапи 3 і 7) — `lastFeedback` лише заповнюється.
- Тексти — українською, рівно як у Stage-02/контракті (з `’` де вказано).

**ПЕРЕВІРКА (ЧЕСНО):**

1. Автоматично доступні лише: `cd frontend/escape-room-ui; npx ng build` (без помилок і попереджень) і за потреби проксі-negotiate (як у частині A).
2. Візуальну перевірку (заглушка показує 'connected', F5 не ламає стан) ти виконати НЕ можеш — браузерної автоматизації немає. У звіті чесно зазнач, що її виконує людина. НЕ пиши «перевірено» наосліп.

**ПРОЦЕС:**

1. Коротко випиши план.
2. Реалізуй; після кожного кроку `ng build`.
3. `git status`; коміт ≤ 10 файлів: `feat(frontend): stage 2B — GameHubService on Signals (reconnect, session restore, local timer)`. Пуш не роби.
4. Короткий звіт: що створено, build-результат, явні переліки «що перевірено автоматично / що перевіряє людина», відхилення.

Якщо виявиш суперечність у документації — не вигадуй, зупинись і напиши питання.

---

## Частина C — Лобі, рендеринг через @if, ігрова заглушка + повна перевірка

> Виконуй лише цю частину. Частини A і B уже виконані.

Ти реалізуєш Етап 2 (частина C, фінальна) проєкту «Операція: Північ». Частини A (фундамент, моделі) і B (`GameHubService`) уже в репозиторії. Завдання — Лобі, умовний рендеринг Лобі ↔ ігровий екран, оверлей перепідключення і повна перевірка Етапу 2.

**СПОЧАТКУ ПРОЧИТАЙ** (інструментами, не вставляй у чат):

- `AGENTS.md` — frontend-конвенції + правило Git (коміт ≤ 10 файлів);
- `Docs/ActionContract.md` — §2–§4, §7;
- `Docs/Stages/Stage-02-Frontend-Lobby.md` — кроки 2.4, 2.5 і «Критерій перевірки»;
- `Docs/Stages/Stage-01-Status.md` — розділ 4;
- існуючий код частин A/B (`game.models.ts`, `action-types.ts`, `game-hub.service.ts`, `styles.css`/`@theme`, фактичні назви файлів AppComponent).

**СТВОРИ/ЗМІНИ:**

1. `src/app/features/lobby/lobby.component.ts` (+ шаблон) — РІВНО за Stage-02 крок 2.4:
   - поле «Ваше ім'я» (2–20 символів; помилка — з сервера або локально);
   - вкладки «Створити нову гру» / «Приєднатися до партнера»;
   - поле коду (4 латинські літери, авто-uppercase, `maxlength=4`); якщо в URL є `?room=ABCD` — підставити код і відкрити вкладку приєднання;
   - червоний банер `errorMessage()`; кнопки заблоковані, поки `connectionState() !== 'connected'`, а також під час запиту (локальний `loading`-сигнал);
   - кімната очікування (`status === 'WaitingForPlayers'`): великий код кімнати + «Скопіювати код» (clipboard + «Скопійовано!»; якщо `navigator.clipboard` недоступний — fallback: виділити код для ручного копіювання), анімований індикатор «Очікуємо підключення другого гравця…» (анімацію вимикати за `prefers-reduced-motion`), «Скасувати / Вийти» → `leaveRoom()`.
2. РЕНДЕРИНГ: `app.routes.ts` лишається МІНІМАЛЬНИМ (порожній масив або один технічний маршрут) — повноцінну маршрутизацію НЕ будувати: без `router.navigate`, без guard-ів, без router-outlet-навігації. Перемикання Лобі ↔ ігровий екран — через `@if` у AppComponent: Лобі при `roomState() === null`; ігровий екран за кроком 2.5 (ім'я та онлайн-статус партнера, роль, локальний таймер MM:SS із `remainingSeconds()`); оверлей «З'єднання втрачено. Перепідключаємось…» при `connectionState() === 'reconnecting'`. ТИМЧАСОВУ заглушку частини B замінити цим рендерингом.
3. Стилі — Tailwind у палітрі `@theme` (темно-синій/смарагдовий фон, золоті/червоні акценти); сучасний синтаксис шаблонів (`@if`/`@for`/`@switch`); OnPush; доступність без надмірностей (`label`, `aria-label`).
4. Створи `Docs/Stages/Stage-02-Status.md` за патерном `Stage-01-Status.md`: що виконано, результати перевірок, нюанси/відхилення, нотатки для Етапу 3.

**ОБОВ'ЯЗКОВІ ВИМОГИ:**

- UI українською; жодних `localhost:5000` у `src`; жодних рядкових літералів дій — тільки `ACTIONS`.
- Стан — лише через сигнали сервіса; локальний стан компонента — мінімально.

**ПЕРЕВІРКА:**

1. `cd frontend/escape-room-ui; npx ng build` — без помилок.
2. Ручний сценарій (бекенд `dotnet run --project backend/OperationMidnight.Api` + `npx ng serve`): два вікна (звичайне + інкогніто) — створити кімнату → побачити код → приєднатися другим → обидва на ігровому екрані, імена й онлайн-статуси партнерів, таймер MM:SS іде локально й синхронно; F5 в обох вікнах повертає в кімнату без втрати стану; третє вікно за тим самим кодом отримує банер («Кімната вже заповнена.» / «Гра в цій кімнаті вже почалася.» — тексти дає бекенд). Якщо браузерної автоматизації не маєш — покроково звір код із сценарієм, запусти `ng build` і чесно познач у звіті, що повну ручну перевірку виконує людина. НЕ пиши «перевірено» наосліп.
3. `git status`; коміти ≤ 10 файлів: `feat(frontend): stage 2C — lobby, conditional rendering, game stub, reconnect overlay` і `docs: add stage 2 status file`. Пуш не роби.
4. Короткий звіт: що створено, build, що перевірено автоматично / що — людиною, відхилення.

Якщо виявиш суперечність у документації — не вигадуй, зупинись і напиши питання.
