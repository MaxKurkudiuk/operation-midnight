# Етап 4: Кімната 1 — «Вітальня та Комора ельфів»

## Мета етапу
Реалізувати повну серверно-клієнтську логіку першої кімнати: кооперативну загадку з ялинковою гірляндою (відкриває шухляду каміна) та зв'язку «Радіо → Настінний годинник» з гейтом `isRadioSolved` (відчиняє двері в Кімнату 2). Точні payload, тексти фідбеку й константи — у [`Docs/ActionContract.md`](../ActionContract.md) (§5, «Кімната 1»).

## Логіка кооперативу Кімнати 1
1. **Етап А (Гірлянда):**
   - `Player2` бачить на дошці ельфів малюнок ялинки з порядком кольорів: **Червоний → Синій → Жовтий → Зелений → Червоний**.
   - `Player1` натискає кольори на гірлянді (`R1_PRESS_GARLAND_COLOR`). Сервер додає колір у `garlandSequence`. На 5-му кліку: збіг із еталоном → `isGarlandSolved = true`, `isDrawerOpen = true`; інакше `garlandSequence` очищається, фідбек «Гірлянда згасла, спробуйте інший порядок.» (`sound: "error"`).
   - `R1_RESET_GARLAND` очищає поточну послідовність (поки гірлянда не вирішена).
2. **Етап Б (Шухляда → Радіо → Годинник):**
   - Коли `isDrawerOpen == true`, `Player1` у `DrawerModal` бачить записку з частотою **`104.5 FM`** (це не дія сервера — лише відображення стану).
   - `Player2` у `RadioModal` змінює частоту кроками ±0.5 (`R1_TUNE_RADIO`, діапазон 88.0–108.0). При `|frequency − 104.5| < 0.01` → `isRadioSolved = true` і в `sharedNotes` додається `"Радіо 104.5 FM: куранти пробили 03:45"` (без дублікатів). Інші частоти — `success: false`, «Лише шум ефіру…», `sound: null`.
   - `Player1` у `ClockModal` вибирає години `00..23` і хвилини `00/15/30/45` та надсилає `R1_SET_CLOCK` з `{ "hour": number, "minute": number }`. **Гейт:** без `isRadioSolved` сервер відхиляє дію («Спочатку дізнайтеся час із радіо.»). Якщо `hour == 3 && minute == 45` → `isClockSolved = true`, `currentRoomIndex = 2`; обидва гравці бачать Кімнату 2 через `StateUpdated`.

## Кроки реалізації

### Крок 4.1: Backend — каркас хендлерів і `Room1PuzzleHandler`
1. **`Puzzles/IPuzzleHandler.cs`:**
   ```csharp
   public sealed record PuzzleResult(ActionFeedbackDto Caller, ActionFeedbackDto? Partner = null);

   public interface IPuzzleHandler
   {
       int RoomIndex { get; }
       PuzzleResult Handle(GameRoom room, PlayerRole role, string actionType, JsonElement payload);
   }
   ```
2. **`Puzzles/ActionTypes.cs`** — константи для всіх дій із контракту (`R1_*`, `R2_*`, `R3_*`) і набори для перевірки в хабі: `Room1Actions`, `Room2Actions`, `Room3Actions` (`IReadOnlySet<string>`), методи `IsKnown(string actionType)` (дія є в будь-якій кімнаті) та `IsActionOfRoom(int roomIndex, string actionType)`. Семантика з контракту §1: дія, відома в іншій кімнаті → «Ця дія зараз недоступна.», дія, невідома ніде → «Невідома дія.».
3. **`Hubs/GameHub.cs`** — у `PerformAction` (під `lock (room.SyncLock)`, після перевірки статусу) додай перевірку `actionType`: `!ActionTypes.IsKnown(actionType)` → `Невідома дія.`; `!ActionTypes.IsActionOfRoom(room.CurrentRoomIndex, actionType)` → `Ця дія зараз недоступна.`; далі — пошук хендлера за `RoomIndex == room.CurrentRoomIndex` (якщо хендлера кімнати ще не зареєстровано — `Невідома дія.`) і виклик `Handle`. Snapshot і `StateUpdated` — без змін.
4. **`Puzzles/Room1PuzzleHandler.cs`** (`RoomIndex => 1`) — чистий синхронний хендлер, без `IHubContext`/`await`:
   - payload десеріалізуй у приватні `record`-и (`PressGarlandColorRequest(string? Color)`, `TuneRadioRequest(JsonElement? Frequency)`, `SetClockRequest(JsonElement? Hour, JsonElement? Minute)`), будь-яка помилка розбору/типу → `{ false, "Некоректні дані дії." }`;
   - реалізуй 4 дії строго за таблицями контракту: перевірка ролі (`"Ця дія недоступна для вашої ролі."`), валідація значень (білий список кольорів, `hour 0..23`, `minute 0..59`, частота 88.0..108.0), повторні дії над вирішеним кроком → `success: true` з інформаційним повідомленням без зміни стану, гейт годинника, нотатка через `room.AddSharedNote(...)`, перехід `room.CurrentRoomIndex = 2` без скидання стану кімнат;
   - `default`-гілка для невідомого `actionType` (у грі його вже відсікає хаб, потрібно для прямих тестів): `ActionTypes.IsKnown(actionType)` → `{ false, "Ця дія зараз недоступна." }`, інакше → `{ false, "Невідома дія." }`.
5. **`Program.cs`**: `builder.Services.AddSingleton<IPuzzleHandler, Room1PuzzleHandler>();` (DI вже передає `IEnumerable<IPuzzleHandler>` у хаб).
6. **Тести** `backend/OperationMidnight.Api.Tests/Puzzles/Room1PuzzleHandlerTests.cs`:
   - гірлянда: правильна послідовність → `isGarlandSolved`/`isDrawerOpen`; хибний 5-й колір → скидання й `sound: "error"`; невідомий колір; `R1_RESET_GARLAND`; прес на вирішеній гірлянді не змінює стан;
   - радіо: межа `104.5 ± 0.009` / `104.5 + 0.01`; значення поза 88..108; нотатка додається один раз; невідома роль;
   - годинник: відмова без радіо; `03:45` окремо й у парі з `minute`; невірний час не змінює `currentRoomIndex`; некоректні типи/межі; перехід на `2`; поки `isRadioSolved == false`, `isClockSolved` лишається `false`;
   - невідомий `actionType` → `Невідома дія.`; дія іншої кімнати (напр., `R2_SEND_TUBE`) → `Ця дія зараз недоступна.`.

### Крок 4.2: Хотспоти Кімнати 1 (`rooms.config.ts`)
- **Player1:** `garland` (ялинка), `drawer` (шухляда каміна), `clock` (годинник).
- **Player2:** `elf-board` (дошка), `radio` (радіо).
- Перевір координати через `?debug=true` (режим із Етапу 3).

### Крок 4.3: Модальні компоненти Angular (`src/app/features/game/puzzles/room1/`)
Усі — standalone, `OnPush`, рендеряться всередині `PuzzleModalWrapperComponent` у `GameContainerComponent` (`@switch` по `activeModal()`), дані беруть із `gameHub.roomState()`, дії — через `gameHub.performAction(ACTIONS.…, payload)`:
1. `GarlandModalComponent` (`Player1`): 5 індикаторів поточного вводу (`room1.garlandSequence`) + 4 кнопки кольорів (Червоний/Синій/Жовтий/Зелений) + «Скинути». Після вирішення — стан «Гірлянда сяє!».
2. `DrawerModalComponent` (`Player1`): `!isDrawerOpen` → «Шухляда заблокована магічним замком від ялинки»; відкрита → картка з частотою **`104.5 FM`**.
3. `ClockModalComponent` (`Player1`): селект годин `00..23`, хвилини `00/15/30/45`, кнопка «Встановити стрілки» (надсилає числа `{hour, minute}`, не рядок). Якщо `!isRadioSolved` — підказка «Спочатку налаштуйте радіо» (сервер однаково перевірить гейт).
4. `ElfBoardModalComponent` (`Player2`): стилізований дитячий малюнок ялинки з пронумерованими кольоровими кульками (`1: Червона`, `2: Синя`, `3: Жовта`, `4: Зелена`, `5: Червона`).
5. `RadioModalComponent` (`Player2`): кнопки `−0.5` / `+0.5` у діапазоні 88.0–108.0 з відображенням поточної `room1.radioFrequency`; при `room1.isRadioSolved` показує розшифроване повідомлення «Куранти пробили 03:45».

## Критерій перевірки
1. `dotnet test backend/OperationMidnight.Api.Tests` і `npx ng build` — без помилок.
2. З двох вікон у Кімнаті 1 пройти ланцюжок «Малюнок → Гірлянда → Шухляда → Радіо → Годинник» і переконатися, що обидва вікна синхронно перейшли в Кімнату 2.
3. Спроба P1 виставити `03:45` до того, як P2 налаштував радіо, відхиляється сервером; хибна послідовність гірлянди скидається.
