# Стан Етапу 2 — Frontend: Angular 21 каркас, SignalR-сервіс та Лобі

**Статус: ✅ Виконано** · Оновлено: 2026-12-26

Посилання: план [`Stage-02-Frontend-Lobby.md`](./Stage-02-Frontend-Lobby.md) · промпти [`Stage-02-Prompts.md`](./Stage-02-Prompts.md) · протокол [`../ActionContract.md`](../ActionContract.md) · стан бекенду [`Stage-01-Status.md`](./Stage-01-Status.md).
Історія: 7 комітів від `03195ed` (скафолдинг) до `c323e06` (частина C) у `main` (не запушено): 2A (Tailwind/проксі/моделі/.gitignore), 2B (сервіс), 2C (лобі/рендеринг).

## 1. Результати перевірок

- `cd frontend/escape-room-ui; npx ng build` — 0 помилок / 0 попереджень (частини A, B, C); initial ~306 kB raw (ліміт 500 kB).
- `dist`-CSS містить реальні класи палітри (`bg-night-900`, `text-gold-400`, `border-berry-500`, `bg-pine-500`), `motion-safe`-варіанти (медіа `prefers-reduced-motion`), анімації та довільні значення — файл не порожній.
- Дим-тест проксі (сценарій частини A, п. 3; підтверджено у частині B): бекенд на `:5000` + `ng serve` на `:4200`, POST `/hubs/game/negotiate` → JSON із connectionId (→ 200).
- **Повний ручний сценарій (два вікна, F5, третє вікно) виконує ЛЮДИНА** — браузерної автоматизації немає. У частині C зроблено покрокове звірення коду зі сценарієм (див. §4); живі результати — за людиною.

## 2. Що виконано

### 2.1 Фундамент (частина A)

- `frontend/escape-room-ui` — Angular 21 (локальний CLI 21), standalone, zoneless. Фактичні згенеровані назви НЕ перейменовані: `src/app/app.ts` (клас `App`), `src/app/app.html`, `src/app/app.config.ts`, `src/app/app.routes.ts`.
- Tailwind CSS v4: `@tailwindcss/postcss` + `.postcssrc.json`; палітра `@theme` у `src/styles.css` (night/pine/gold/berry/snow). Жодного `tailwind.config.js`, жодних `@tailwind`-діректив.
- `proxy.conf.json`: `/hubs` → `http://localhost:5000` (`ws: true`, `changeOrigin`); підключено в `angular.json` → serve. В `src` — жодного `localhost:5000`, лише відносний `/hubs/game`.
- `@microsoft/signalr`; у кореневий `.gitignore` додано `dist/` та `.angular/`.

### 2.2 Моделі (`src/app/core/models/`)

- `game.models.ts` — дзеркала DTO §4: union-типи (`PlayerRole`, `GameStatus`, `FeedbackSound`, `GarlandColor`, `RibbonColor`, `StickerType`), `GiftOrder`, `LetterEntry`, `Room1State`/`Room2State`/`Room3State`, `PlayerInfoDto`, `RoomStateDto`, `JoinResultDto`, `ActionFeedbackDto` (camelCase, enum-и рядками).
- `action-types.ts` — `ACTIONS`: 11 назв дій з §5; коментар про звірку символ у символ з `Puzzles/ActionTypes.cs` (Етап 4).

### 2.3 Сервіс (частина B) — `src/app/core/services/game-hub.service.ts`

- `GameHubService` (`providedIn: 'root'`): сигнали `connectionState`/`roomState`/`myRole`/`lastFeedback`/`errorMessage`; computed `isInGame`, `remainingSeconds`, `isPartnerOnline`.
- Підключення: `withUrl('/hubs/game')`, нескінченний reconnect з бекофом до 10 с (тільки `nextRetryDelayInMilliseconds`); `StateUpdated` → `applyState`; `ActionFeedback` → `lastFeedback`; `onreconnecting` → `'reconnecting'`; `onreconnected` → `'connected'` + повторний `Reconnect(сесія)`; `onclose` → `'disconnected'`.
- `tryRestoreSession()` (sessionStorage `om.roomCode`/`om.playerToken`; при `success:false` — чищення сесії та `errorMessage` із сервера); `createRoom`/`joinRoom` (нормалізація коду `trim().toUpperCase()`, збереження сесії, помилки → `errorMessage`); `performAction` (мережева помилка → канонічний текст «Помилка з’єднання. Спробуйте ще раз.», апостроф U+2019); `leaveRoom()` (чищення сесії/сигналів, `stop()` → `start()`).
- Локальний таймер: якір `{base, at, running}` + сигнал `tick` (один `setInterval` ~500 мс, лише коли `running`); `computed` обов'язково читає `tick`; `Won`/`Lost` — заморожені значення з DTO.

### 2.4 Лобі (частина C) — `src/app/features/lobby/lobby.component.ts` + `lobby.component.html`

- Форма: поле «Ваше ім’я» (локальна валідація 2–20 — точне дзеркало серверного тексту); вкладки «Створити нову гру» / «Приєднатися до партнера»; поле коду — 4 латинські A–Z (санітизація + авто-uppercase, `maxlength=4`); `?room=ABCD` у URL → підставити код і відкрити вкладку приєднання.
- Червоний банер `errorMessage()` (`role=alert`); кнопки заблоковані, поки `connectionState() !== 'connected'`, а також під час запиту (локальний `loading`-сигнал).
- Кімната очікування (`WaitingForPlayers`): великий код + «Скопіювати код» (clipboard + «Скопійовано!»; fallback — виділення коду через Range/Selection + підказка); індикатор «Очікуємо підключення другого гравця…» з `motion-safe:animate-pulse` (вимикається за `prefers-reduced-motion`); «Скасувати / Вийти» → `leaveRoom()`.

### 2.5 Рендеринг і заглушка ігрового екрана (частина C) — `app.ts`, `app.html`

- `app.routes.ts` — мінімальний (порожній масив); без `router.navigate`, guard-ів, router-outlet-навігації. Перемикання Лобі ↔ ігровий екран — через `@if` в AppComponent: `hub.isInGame()` → ігровий екран, інакше `<app-lobby />` (тобто `roomState() === null` або `WaitingForPlayers`).
- Заглушка ігрового екрана (крок 2.5): роль (`ROLE_LABELS`), власне ім'я (`player1`/`player2` за `myRole()`), ім'я партнера + онлайн-статус (готовий `hub.isPartnerOnline`, не перераховується), локальний таймер MM:SS (`formatMMSS(remainingSeconds)` — хелпер частини B перевикористано); для `Won`/`Lost` — статус і витрачений час з `elapsedSeconds`.
- Оверлей «З’єднання втрачено. Перепідключаємось…» — за `connectionState() === 'reconnecting'` (fixed, `role=alert`, спиннер `motion-safe:animate-spin`).
- `tryRestoreSession()` у конструкторі App — без змін щодо частини B; тимчасову заглушку шаблону замінено цим рендерингом.

## 3. Нюанси та відхилення від Stage-02

1. **Червоний банер — не лише серверні помилки**: `createRoom`/`joinRoom` ловлять і МЕРЕЖЕВІ помилки (канонічний текст «Помилка з’єднання. Спробуйте ще раз.», U+2019), а невдалий `start()` дає «Не вдалося підключитися до сервера. Перевірте, чи запущено бекенд.» (рішення частини B).
2. **`errorMessage()` не очищається `leaveRoom()`** — очищується наступним успішним create/join або перемиканням вкладок у формі лобі (`GameHubService.clearError()`; follow-up після ручної перевірки). На практиці: щоб потрапити в кімнату очікування, має відбутися успішний `createRoom` (банер очищується), тому після «Скасувати / Вийти» банер не з'являється; банер рендериться лише у гілці форми.
3. **Бекенд не запущено на старті**: `start()` падає → `'disconnected'` + банер; кнопки лишаються заблоковані до перезавантаження сторінки (автоматичний reconnect SignalR не стартує для невстановленого з'єднання). Рішення частини B — у частині C не змінювалося.
4. **Небезпечний `Reconnect`** (`success:false`, наприклад сесію не знайдено): сервіс сам чистить сесію, `roomState=null`, `myRole='None'` і ставить `errorMessage` із сервера — за `@if`-рендерингом застосунок автоматично повертається до форми лобі з банером (навіть якщо гравець був на ігровому екрані). Звірено покроково (§4, п. 4).
5. **Локальні тексти валідації** — точні дзеркала серверних (контракт §2): в «ім'я» апостроф ASCII — як у `RoomManager.cs`; власні UI-тексти (підписи, оверлей) використовують апостроф U+2019.
6. **Ігровий екран — заглушка**: дій і сцен кімнат немає (крок 2.5; Етапи 3–6); `ACTIONS` в UI поки не використовується; тости/звук не будувалися (Етапи 3 і 7) — `lastFeedback` лише заповнюється.
7. **Анімації** — лише вбудовані утиліти Tailwind з `motion-safe:`-варіантом (pulse-індикатор, спиннер оверлея); кастомних keyframes немає.
8. **Fallback копіювання** — коли `navigator.clipboard` недоступний або відмовлено: код виділяється (Range + Selection) з підказкою «Код виділено — скопіюйте його вручну.»; підтвердження/підказка зникають через 2,5 с (таймер очищається в `ngOnDestroy`).

## 4. Покрокове звірення коду з ручним сценарієм (частина C; жива перевірка — за людиною)

За «Критерієм перевірки» Stage-02:

1. **Створити → код → приєднатися.** Вікно 1: `createRoom` → `WaitingForPlayers` → кімната очікування з великим кодом (F5 не втрачає: сесія в sessionStorage). Вікно 2 (інкогніто): форма лобі, вкладка приєднання (за потреби `?room=CODE` автоматично підставляє код і відкриває вкладку) → `joinRoom` → сервер ставить `InProgress` і розсилає `StateUpdated` → в обох вікнах `isInGame()` → ігровий екран: імена (player1/player2 за myRole), ролі, онлайн-статус партнера (`isConnected` із стану), таймер MM:SS рахується локально (якір + tick 500 мс) і синхронізується з `remainingSeconds` сервера.
2. **F5 в обох вікнах.** `tryRestoreSession()` → `Reconnect` (працює для будь-якого статусу) → `applyState` → кімната очікування/ігровий екран відновлюються без втрати стану; якір таймера заново заякорений від `remainingSeconds`.
3. **Третє вікно за тим самим кодом.** `JoinRoom` → `success:false` → «Кімната вже заповнена.» / «Гра в цій кімнаті вже почалася.» (тексти дає бекенд) → `errorMessage` → червоний банер у формі лобі (`role=alert`).
4. **Розрив/перепідключення.** `onreconnecting` → оверлей; `onreconnected` → `'connected'` + повторний `Reconnect`; якщо сервер уже не знає сесію — автоматичне повернення до лобі з банером (нюанс 4).

Жива перевірка цього сценарію (два вікна, інкогніто, F5, третє вікно) — на боці людини; автоматично доступні лише `ng build` і дим-тест проксі.

## 5. Нотатки для Етапу 3 (тости, звук, ігровий екран)

- **Тост/звук**: `lastFeedback` уже заповнюється (результат `PerformAction` + подія `ActionFeedback` лише партнеру); тост 3 с з перезапуском таймера новим фідбеком; звук — лише за полем `feedback.sound` (`null` — без звуку), технічні помилки завжди `sound: null`; Mute в `localStorage`; `AudioContext.resume()` на першому жесті; локальні кліки — `SoundService.playClick()`.
- **Ігровий екран**: замінювати заглушку в `app.html` (або винести у власний компонент); дії — лише через `ACTIONS` з `action-types.ts`; стан — `hub.roomState()`, поточна кімната — `currentRoomIndex`; `DevSetRoom`/`DevSetRemaining` — лише Development.
- **Таймер**: `remainingSeconds` — готовий computed з `tick`; витрачений час для `Won`/`Lost` — з `elapsedSeconds` (не рахувати наново, час заморожений на сервері).
- **Оверлей перепідключення глобальний** (в `app.html`) — у компонентах сцен не дублювати; онлайн-статус партнера — готовий `hub.isPartnerOnline`.
- **Етап 4**: звірити `action-types.ts` з `Puzzles/ActionTypes.cs` символ у символ; назви дій у фронтенді — джерело для хендлерів.
- Ручний acceptance-сценарій §4 бажано прогнати людиною до початку Етапу 3 (жива перевірка SignalR у браузері).
