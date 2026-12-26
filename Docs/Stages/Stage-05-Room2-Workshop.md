# Етап 5: Кімната 2 — «Майстерня іграшок та Конвеєр»

## Мета етапу
Реалізувати механіку другої кімнати: кооперативне пакування 3 подарунків на конвеєрі за каталогом листів (дані — зі стану, без дублювання на клієнті) та передачу капсули пневмопоштою від `Player1` до `Player2` із кодом від гаража. Точні payload, тексти й константи — у [`Docs/ActionContract.md`](../ActionContract.md) (§4 `Room2State`, §5 «Кімната 2», §6).

## Логіка кооперативу Кімнати 2
1. **Етап А (Пакування 3 подарунків):**
   - `GiftOrders` (у `Room2State`, несе сервер) — 3 замовлення конвеєра; поточне = `giftOrders[packedGiftsCount]`:
     1. *Оленка*, **1.2 кг** → бант **Red**, наліпка **Snowflake**;
     2. *Максим*, **3.5 кг** → бант **Gold**, наліпка **Star**;
     3. *Софійка*, **0.8 кг** → бант **Green**, наліпка **Tree**.
   - `LetterArchive` (8 записів: ці 3 дитини + 5 додаткових) — каталог для пошуку в `LetterArchiveModal` (`Player2`); обидва списки формуються з `GameRules` і приходять у `Room2State`, клієнт нічого не дублює.
   - `Player1` у `ConveyorModal` бачить ім'я та вагу поточної коробки, обирає бант і наліпку, надсилає `R2_PACK_GIFT`. Збіг → `packedGiftsCount++`; не збіг → стан без змін, фідбек «Брак пакування! Перевірте вимоги в листі дитини.» (`sound: "error"`). При `packedGiftsCount == 3` повторна спроба → `success: true`, «Усі подарунки вже запаковано.» без зміни стану.
2. **Етап Б (Пневмопошта та код від гаража):**
   - `Player1` у `PneumaticSendModal` натискає «Відправити капсулу» (`R2_SEND_TUBE`). **Гейт:** лише при `packedGiftsCount == 3`; інакше «Спочатку запакуйте всі 3 подарунки.». Встановлює `isPackageSent = true`.
   - `Player2` у `PneumaticReceiveModal`: поки `!isPackageSent` — «Капсула ще в дорозі…»; після — кнопка «Відкрити капсулу» (`R2_OPEN_PACKAGE`, лише при `isPackageSent`) → `isPackageOpened = true`, нотатка `"Перфокарта з капсули: код від гаража 2027"`, показ перфокарти **`2027`**.
   - `Player1` у `GarageDoorModal` вводить код (`R2_UNLOCK_GARAGE`). **Гейт:** без `isPackageOpened` замок «не реагує» (код не перевіряється). Код `2027` після `Trim()` → `currentRoomIndex = 3`, обидва переходять у Кімнату 3. Інакше — «Невірний код.» (`sound: "error"`).

## Кроки реалізації

### Крок 5.1: Backend — `GameRules` і `Room2PuzzleHandler`
1. **`Puzzles/GameRules.cs`** (спільні константи; дописуй сюди й дані Кімнати 3 на Етапі 6):
   - `GarlandReference = ["Red", "Blue", "Yellow", "Green", "Red"]`, `AllowedGarlandColors`;
   - `RadioTargetFrequency = 104.5`, `RadioMin = 88.0`, `RadioMax = 108.0`;
   - `ClockTargetHour = 3`, `ClockTargetMinute = 45`;
   - `GarageCode = "2027"`, `CoordinatesCode = "NP9024"`;
   - домени `AllowedRibbons = ["Red", "Gold", "Green"]`, `AllowedStickers = ["Snowflake", "Star", "Tree"]`;
   - `GiftOrders` (3 `GiftOrder`) і `LetterArchive` (8 `LetterEntry`: Оленка Red/Snowflake, Максим Gold/Star, Софійка Green/Tree, Богдан Gold/Snowflake, Даринка Red/Star, Ілля Green/Snowflake, Марта Green/Star, Тарас Red/Tree);
   - статичні фабрики `CreateRoom2State()` (наповнює `GiftOrders`/`LetterArchive` копіями) і тексти нотаток.
2. **`Puzzles/Room2PuzzleHandler.cs`** (`RoomIndex => 2`, впроваджує `IPuzzleHandler`) — чисті синхронні дії за контрактом:
   - `R2_PACK_GIFT` (`Player1`, payload `{ ribbonColor, stickerType }`): валідація типів і білих списків (невірно → «Некоректні дані дії.»); `packedGiftsCount == 3` → інформаційний успіх; порівняння з `room.Room2.GiftOrders[room.Room2.PackedGiftsCount]`; збіг → інкремент і `"Подарунок для {name} запаковано ({n}/3)."` (`sound: "success"`); не збіг → `sound: "error"`, стан без змін.
   - `R2_SEND_TUBE` (`Player1`, `{}`): вже відправлено → інформаційний успіх; `< 3` → відмова; інакше `IsPackageSent = true`.
   - `R2_OPEN_PACKAGE` (`Player2`, `{}`): вже відкрито → інформаційний успіх; `!IsPackageSent` → «Капсула ще не надійшла.»; інакше `IsPackageOpened = true` + нотатка.
   - `R2_UNLOCK_GARAGE` (`Player1`, `{ code }`): порожній код → «Введіть код.»; `!IsPackageOpened` → «Замок не реагує. Схоже, потрібен код із капсули.» (навіть якщо код 2027); `code.Trim() == "2027"` → `CurrentRoomIndex = 3`; інакше «Невірний код.».
   - невідомий `actionType` (у грі його вже відсікає хаб, потрібно для прямих тестів): `ActionTypes.IsKnown(actionType)` → «Ця дія зараз недоступна.», інакше → «Невідома дія.».
3. **Ініціалізація стану:** у `RoomManager.CreateRoom` (або конструкторі `GameRoom`) створюй `Room2 = GameRules.CreateRoom2State()`, щоб `GiftOrders`/`LetterArchive` завжди були заповнені.
4. **`Program.cs`**: `builder.Services.AddSingleton<IPuzzleHandler, Room2PuzzleHandler>();`.
5. **Тести** `Room2PuzzleHandlerTests.cs`: кожне з 3 замовлень (правильно/неправильно, зокрема переплутані бант і наліпка); 4-та спроба пакування; невідомі значення/типи; `SEND` при `0..2` і при `3`; повторний `SEND`; `OPEN` до `SEND` і після; нотатка додається один раз; `UNLOCK` до відкриття капсули з кодом `2027` (відмова, кімната не змінюється), після відкриття з `" 2027 "` (успіх, `CurrentRoomIndex == 3`), з невірним кодом; чужі ролі.

### Крок 5.2: Хотспоти Кімнати 2 (`rooms.config.ts`)
- **Player1:** `conveyor` (пульт пакувальної машини), `pneumatic-send` (труба пневмопошти), `garage-door` (кодовий замок дверей).
- **Player2:** `letter-archive` (каталог дитячих листів), `pneumatic-receive` (приймальний лоток пневмопошти).

### Крок 5.3: Модальні компоненти Angular (`src/app/features/game/puzzles/room2/`)
1. `ConveyorModalComponent` (`Player1`): картка поточної коробки з `room2.giftOrders[room2.packedGiftsCount]` (Ім'я, Вага, прогрес `X / 3`), вибір банта (Червоний/Золотий/Зелений) і наліпки (Сніжинка/Зірка/Ялинка), кнопка «Запакувати». Коли `packedGiftsCount === 3` — стан «Усі подарунки запаковано» замість форми.
2. `PneumaticSendModalComponent` (`Player1`): кнопка «Відправити капсулу» (заблокована, поки `packedGiftsCount < 3`); після `isPackageSent` — «Капсулу відправлено. Чекайте на партнера.».
3. `GarageDoorModalComponent` (`Player1`): цифрова клавіатура `0–9` + `⌫` для 4-значного коду; якщо `!isPackageOpened` — підказка «Замок не реагує. Схоже, потрібен код із капсули.» і поле вводу неактивне.
4. `LetterArchiveModalComponent` (`Player2`): пошук за іменем по `room2.letterArchive` (регістронезалежно), картки з вимогами: бант і наліпка українськими назвами (мапа значень `Red/Gold/Green` → Червоний/Золотий/Зелений, `Snowflake/Star/Tree` → Сніжинка/Зірка/Ялинка — спільна для UI).
5. `PneumaticReceiveModalComponent` (`Player2`): `!isPackageSent` → «Капсула ще в дорозі…»; `isPackageSent && !isPackageOpened` → кнопка «Відкрити капсулу»; `isPackageOpened` → зображення перфокарти з кодом **`2027`**.

## Критерій перевірки
1. `dotnet test backend/OperationMidnight.Api.Tests` і `npx ng build` — без помилок.
2. Повне тестування Кімнати 2 у двох вікнах: пакування 3 подарунків (з хибною спробою), відправка капсули, відкриття P2, введення `2027` P1 → обидва переходять у Кімнату 3.
3. Спроба P1 ввести `2027` до відкриття капсули відхиляється сервером; спроба відправити капсулу до пакування 3 подарунків — теж.
