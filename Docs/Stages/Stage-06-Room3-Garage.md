# Етап 6: Кімната 3 — «Диспетчерська санчат» та Фінал гри

## Мета етапу
Реалізувати фінальну локацію: балансування енергії двигунів у реальному часі між двома екранами, введення коду маршруту з радара, синхронне натискання «ПУСК» із вікном `Game:LaunchWindowSeconds` (типово 3 с) та екрани перемоги/поразки. Точні payload, тексти, поля стану — у [`Docs/ActionContract.md`](../ActionContract.md) (§4 `Room3State`, §5 «Кімната 3», §6).

## Логіка кооперативу Кімнати 3

### Етап А — Балансування генератора
- `Player2` має 4 тумблери (`generatorSwitches[0..3]`, початково всі `false`).
- База: `engineTemp = 20 °C`, `engineVoltage = 110 V`. Показники **завжди перераховуються з нуля** як сума внесків усіх увімкнених тумблерів:

| Тумблер (`index`) | Температура | Напруга |
| :---: | :---: | :---: |
| 1 (`0`) | +35 | +60 |
| 2 (`1`) | +25 | +40 |
| 3 (`2`) | +15 | +30 |
| 4 (`3`) | −10 | +20 |

- Зелена зона: `70 <= engineTemp <= 80` і `220 <= engineVoltage <= 240`. `isPowerBalanced` перераховується після кожного перемикання (може ставати `true` і знову `false`).
- **Єдина валідна комбінація серед усіх 16 — тумблери 1, 2, 4 (`index` 0, 1, 3): `20 + 35 + 25 − 10 = 70 °C` і `110 + 60 + 40 + 20 = 230 V`.** Інші комбінації не потрапляють у подвійну зелену зону (напр., 1+2+3 = 95 °C / 240 V — перегрів; 1+2 = 80 °C / 210 V — мало напруги).

### Етап Б — Код маршруту з радара
- Поки `isPowerBalanced == false`, `WeatherRadarModal` у `Player2` показує «Немає живлення від генератора».
- Після стабілізації живлення радар показує код **`NP-90-24`**. `Player1` вводить його в навігатор (`R3_SET_COORDINATES`, гейт `isPowerBalanced`). Нормалізація: верхній регістр, без пробілів і дефісів → порівняння з `NP9024` (тобто `NP-90-24`, `np9024`, `NP 90 24` — усі валідні). Збіг → `isCoordinatesSolved = true`.

### Етап В — Синхронний запуск
- Кнопка «ПУСК» активна лише при `isPowerBalanced && isCoordinatesSolved` (і сервер додатково перевіряє обидві умови в `R3_PRESS_LAUNCH`).
- Перше натискання: сервер записує `UtcNow` у час ініціатора. Партнер отримує подію `ActionFeedback` «Партнер натиснув ПУСК! Тисни зараз!» (`sound: "launch"`) і в `LaunchModal` бачить індикатор «Партнер натиснув» (`player1LaunchPressed`/`player2LaunchPressed`).
- Друге натискання: `|own − partner| <= LaunchWindowSeconds` → `status = Won`, `finishedAtUtc = now` (час заморожується); інакше обидва натискання скидаються, обидва гравці отримують «Розсинхронізація! Натисніть ПУСК одночасно.» (`sound: "error"`).
- Повторне натискання тим самим гравцем **перезаписує** його власний час (див. контракт, `R3_PRESS_LAUNCH` п. 3); якщо партнер уже натиснув — різниця рахується від нового часу.

## Кроки реалізації

### Крок 6.1: Backend — `Room3PuzzleHandler`
1. Доповни `Puzzles/GameRules.cs`: масиви ефектів тумблерів (`SwitchTempDelta = [35, 25, 15, -10]`, `SwitchVoltageDelta = [60, 40, 30, 20]`, `BaseTemp = 20`, `BaseVoltage = 110`, межі), `CoordinatesCode = "NP9024"`; метод перерахунку показників (спільний для хендлера й тестів).
2. **`Puzzles/Room3PuzzleHandler.cs`** (`RoomIndex => 3`; конструктор приймає `IOptions<GameOptions>` для `LaunchWindowSeconds` і `TimeProvider` — у `Program.cs` зареєструй `builder.Services.AddSingleton(TimeProvider.System)`; у тестах підставляється керований `FakeTimeProvider`):
   - `R3_TOGGLE_SWITCH` (`Player2`, `{ index }`; `index` — ціле 0..3, інакше «Некоректні дані дії.»): інвертує тумблер, перераховує `EngineTemp`, `EngineVoltage`, `IsPowerBalanced`. Фідбек: якщо `IsPowerBalanced` → «Живлення в нормі! На радарі з'явився маршрут.» (`sound: "success"`), інакше «Тумблер {index + 1} перемкнуто.» (`sound: "click"`).
   - `R3_SET_COORDINATES` (`Player1`, `{ code }`): `isCoordinatesSolved` уже true → інформаційний успіх; `!isPowerBalanced` → «Навігатор не реагує: немає живлення.»; порожній код → «Введіть код маршруту.»; нормалізуй (upper, прибрати пробіли/дефіси), запиши в `EnteredCoordinates`; `"NP9024"` → `IsCoordinatesSolved = true`, «Маршрут прокладено: NP-90-24!» (`sound: "success"`); інакше «Маршрут не знайдено.» (`sound: "error"`).
   - `R3_PRESS_LAUNCH` (обидві ролі, `{}`) — строго за алгоритмом контракту:
     - гейти: `!isPowerBalanced` → «Пуск заблоковано: живлення не в нормі.»; `!isCoordinatesSolved` → «Пуск заблоковано: маршрут не прокладено.» (обидва `sound: null`, стан без змін);
     - `now = _timeProvider.GetUtcNow().UtcDateTime`; час ініціатора перезаписується;
     - партнер ще не натискав → `Caller = { true, "ПУСК активовано. Чекаємо на партнера…", "launch" }`, `Partner = { true, "Партнер натиснув ПУСК! Тисни зараз!", "launch" }`;
     - обидва натиснули, `diff <= LaunchWindowSeconds` → `room.Status = GameStatus.Won`, `room.FinishedAtUtc = now`; `Caller = { true, "Синхронізація! Санчата злітають!", "victory" }`, `Partner = null`;
     - обидва натиснули, `diff > LaunchWindowSeconds` → обидва `LaunchAtUtc = null`; `Caller` і `Partner` = `{ false, "Розсинхронізація! Натисніть ПУСК одночасно.", "error" }`.
   - Жодних викликів хабу з хендлера: партнерський фідбек повертається через `PuzzleResult.Partner`, розсилку робить `GameHub` (Етап 1, крок 1.5).
   - невідомий `actionType` (у грі його вже відсікає хаб, потрібно для прямих тестів): `ActionTypes.IsKnown(actionType)` → «Ця дія зараз недоступна.», інакше → «Невідома дія.».
3. **`Program.cs`**: `builder.Services.AddSingleton<IPuzzleHandler, Room3PuzzleHandler>();`.
4. **Тести** `Room3PuzzleHandlerTests.cs`:
   - **матриця всіх 16 комбінацій** тумблерів: рівно одна (`0,1,3`) дає `IsPowerBalanced == true` (70 °C / 230 V); стільки ж разів перевір перерахунок після вимкнення тумблера (скидання в `false`);
   - `index` поза 0..3 / не число / не та роль;
   - координати: нормалізація (`NP-90-24`, `np9024`, `NP 90 24`, `np-90-24`), відмова без `IsPowerBalanced`, невірний код, порожній код, повторне введення, `EnteredCoordinates` оновлюється;
   - `R3_PRESS_LAUNCH`: відмова без кожного з гейтів; перше натискання → `Partner != null` з потрібним звуком; різниця `рівно 3.0 с` → `Won`; `3.001 с` → скидання й `Partner` (обидва поля часів `null`); `FinishedAtUtc` виставлено; перезапис власного часу; після `Won` хаб відхиляє будь-яку дію («Гра вже завершена.»);
   - «годинник» тесту: після `Won` `RoomStateProjector` повертає заморожені `remainingSeconds`/`elapsedSeconds`.

### Крок 6.2: Хотспоти Кімнати 3 (`rooms.config.ts`)
- **Player1:** `sleigh-dashboard` (панель приладів і навігатор), `launch` (кнопка «ПУСК»).
- **Player2:** `power-generator` (щиток генератора), `weather-radar` (екран радара), `launch` (кнопка «ПУСК»).
- `launch` в обох ролей відкриває `LaunchModalComponent`.

### Крок 6.3: Модальні компоненти та екрани завершення гри (`puzzles/room3/`, `components/game-over-screen/`)
1. `SleighDashboardModalComponent` (`Player1`): індикатори `engineTemp` (зелена зона 70–80) і `engineVoltage` (220–240) із позначенням зони на шкалі, оновлюються в реальному часі при перемиканні тумблерів партнером; блок навігатора — поле коду + кнопка «Прокласти маршрут» (`ACTIONS.R3_SET_COORDINATES`), неактивне при `!isPowerBalanced` з підказкою «Навігатор не реагує: немає живлення»; при `isCoordinatesSolved` — «Маршрут: NP-90-24».
2. `GeneratorModalComponent` (`Player2`): 4 тумблери (`УВІМК` / `ВИМК`) зі стану `generatorSwitches`; кнопка кожного шле `R3_TOGGLE_SWITCH` з `{ index }`.
3. `WeatherRadarModalComponent` (`Player2`): `!isPowerBalanced` → «Немає живлення від генератора»; інакше — екран радара з кодом **`NP-90-24`** і підказкою «продиктуй код напарнику».
4. `LaunchModalComponent` (обидва): велика кнопка «ПУСК» (неактивна, поки `!(isPowerBalanced && isCoordinatesSolved)` — з переліком, чого бракує: живлення / маршрут); індикатор «Партнер натиснув ПУСК» (для P1 — `player2LaunchPressed`, для P2 — `player1LaunchPressed`); підказка «Рахуйте вголос: 1 — 2 — 3»; клік → `R3_PRESS_LAUNCH`.
5. `GameOverScreenComponent` (замінює заглушку Етапу 3):
   - `Won`: святковий екран, витрачений час = `formatMMSS(roomState.elapsedSeconds)` (заморожене значення, **не** `30:00 − remainingSeconds`), кнопка «Повернутися в головне меню» → `gameHub.leaveRoom()`;
   - `Lost`: «Куранти пробили північ, санчата не встигли злетіти», кнопка «Спробувати ще раз» → `gameHub.leaveRoom()` (повертає в лобі; нова кімната створюється заново);
   - екран перекриває сцену, коли `status === 'Won' || status === 'Lost'`.

## Критерій перевірки
1. `dotnet test backend/OperationMidnight.Api.Tests`, `dotnet build` і `npx ng build` — без помилок.
2. Повне проходження гри у двох вікнах: генератор → радар → навігатор → синхронний «ПУСК» → екран перемоги з коректним витраченим часом.
3. Перевірено: розсинхрон (різниця > 3 с → скидання, обидва бачать повідомлення, повторна спроба успішна); поразка при вичерпанні часу (через `DevSetRemaining` або `Game:RoundMinutes`); «ПУСК» недоступний без обох гейтів (і в UI, і при прямому виклику).
