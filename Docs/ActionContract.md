# Контракт взаємодії: `GameHub`, DTO та дії

Це єдине джерело істини для протоколу між бекендом і фронтендом. Будь-яка зміна дії, payload, DTO або тексту фідбеку вноситься спочатку сюди, потім у `GameHub`/хендлери та `src/app/core/models/*`.

Позначки: **P1** = `Player1`, **P2** = `Player2`, обидва = будь-яка роль.

---

## 1. Загальні правила

1. **Server-Authoritative.** Клієнт лише надсилає `actionType` + `payload`. Усі перевірки (роль, передумови, валідація значень) виконуються на сервері.
2. **Порядок валідації `PerformAction`:**
   1. `roomCode` нормалізується (`Trim().ToUpperInvariant()`), кімната шукається в `RoomManager`. Немає → `{ success: false, message: "Кімнату не знайдено." }`.
   2. Гравець шукається за `playerToken`. Немає → `{ success: false, message: "Сесію не знайдено. Оновіть сторінку." }`.
   3. Під `lock (room.SyncLock)`:
      - `Status == WaitingForPlayers` → `{ success: false, message: "Очікуємо приєднання другого гравця." }`;
      - `Status != InProgress` → `{ success: false, message: "Гра вже завершена." }`;
      - `actionType` невідомий (немає в жодній кімнаті) → `{ success: false, message: "Невідома дія." }`;
      - `actionType` — відома дія іншої кімнати (не поточної `CurrentRoomIndex`) → `{ success: false, message: "Ця дія зараз недоступна." }`;
      - далі — виклик хендлера поточної кімнати (хендлер обирається за `RoomIndex == CurrentRoomIndex`; якщо для кімнати ще немає зареєстрованого хендлера — `{ success: false, message: "Невідома дія." }`);
      - хендлер перевіряє, чи призначена дія ролі гравця (колонка «Роль» у таблицях §5): невідповідність → `{ success: false, message: "Ця дія недоступна для вашої ролі.", sound: null }`, стан кімнати не змінюється; snapshot і `StateUpdated` — як після будь-якої дії (крок 4).
   4. Якщо кроки 1–2 пройдені й гра `InProgress`, хаб **завжди** після дії (навіть якщо хендлер повернув `success: false`) робить snapshot `RoomStateDto` під lock, відпускає lock і розсилає `StateUpdated` у групу `roomCode`.
   5. Якщо хендлер повернув `Partner != null` — хаб надсилає `ActionFeedback(result.Partner)` у групу `roomCode` **крім** конекції ініціатора (`Clients.GroupExcept(roomCode, callerConnectionId)`).
   6. Хаб повертає ініціатору `result.Caller` (результат `PerformAction`).
3. **Технічні помилки** (кімнату не знайдено, токен невалідний, гра завершена) повертаються з `sound: null`; звук помилки (`"error"`) ставиться лише там, де це явно вказано в таблицях дій.
4. **Невалідний payload** (не JSON-об'єкт, відсутнє поле, невірний тип) не кидає виняток: хендлер повертає `{ success: false, message: "Некоректні дані дії." }`.
5. **Ізоляція хендлерів.** Хендлери не викликають `IHubContext`, не роблять `await` і не серіалізують нічого — лише змінюють `GameRoom` і повертають `PuzzleResult`. Broadcast — виключно в `GameHub`/`GameTimerWorker` після виходу з lock.
6. **Тексти повідомлень** — українською, рівно як у таблицях нижче.
7. **Одиниці часу** — тільки `DateTime.UtcNow` (ніякого локального часу клієнта).

---

## 2. Методи хабу (Client → Server)

| Метод | Параметри | Повертає | Примітки |
| :--- | :--- | :--- | :--- |
| `CreateRoom` | `playerName: string` | `JoinResultDto` | Створює кімнату, `Player1` = творець, статус `WaitingForPlayers`. Хаб додає конекцію в групу `roomCode`. |
| `JoinRoom` | `roomCode: string`, `playerName: string` | `JoinResultDto` | Займає місце `Player2`, ставить `InProgress`, `StartedAtUtc = now`, `EndsAtUtc = now + RoundMinutes`. Хаб додає в групу та розсилає `StateUpdated`. |
| `Reconnect` | `roomCode: string`, `playerToken: string` | `JoinResultDto` | Оновлює `ConnectionId`/`IsConnected = true`, повертає в групу, розсилає `StateUpdated`. Працює для будь-якого статусу (включно з `Won`/`Lost`). |
| `PerformAction` | `roomCode: string`, `playerToken: string`, `actionType: string`, `payload: JsonElement` | `ActionFeedbackDto` | Див. розділ 1 та таблиці дій. |
| `DevSetRoom` | `roomCode: string`, `playerToken: string`, `roomIndex: int` | `ActionFeedbackDto` | **Лише `Development`**. Інакше `{ success: false, message: "Невідома дія.", sound: null }`. Ставить `CurrentRoomIndex` (1..3) і розсилає `StateUpdated`. Поведінка й тексти — у таблиці «Dev-методи» нижче. |
| `DevSetRemaining` | `roomCode: string`, `playerToken: string`, `seconds: int` | `ActionFeedbackDto` | **Лише `Development`**. Інакше `{ success: false, message: "Невідома дія.", sound: null }`. Для кімнати `InProgress` ставить `EndsAtUtc = now + seconds` і розсилає `StateUpdated`. Поведінка й тексти — у таблиці «Dev-методи» нижче. |

### Dev-методи (лише `Development`)

Поза `Development` обидва методи повертають `{ success: false, message: "Невідома дія.", sound: null }` і не змінюють стан. Валідація `roomCode`/`playerToken` — як у `PerformAction` (§1, кроки 1–2): `Кімнату не знайдено.` / `Сесію не знайдено. Оновіть сторінку.`.

| Метод | Ситуація | `success` | `message` | `sound` | Ефект |
| :--- | :--- | :---: | :--- | :---: | :--- |
| `DevSetRoom` | `roomIndex` поза 1..3 | false | `Некоректні дані дії.` | null | — |
| | `roomIndex` 1..3 | true | `Кімнату переключено на {roomIndex}.` | null | `currentRoomIndex = roomIndex`, `StateUpdated`; працює за будь-якого статусу кімнати |
| `DevSetRemaining` | `WaitingForPlayers` | false | `Очікуємо приєднання другого гравця.` | null | — |
| | `Won` / `Lost` | false | `Гра вже завершена.` | null | — |
| | `seconds` поза `0..RoundMinutes * 60` | false | `Некоректні дані дії.` | null | — |
| | `InProgress` | true | `Залишок часу встановлено: {seconds} с.` | null | `EndsAtUtc = now + seconds`, `StateUpdated`; перехід у `Lost` — протягом ~0,5 с (тік `GameTimerWorker`) |

### Помилки `CreateRoom` / `JoinRoom` / `Reconnect`

`JoinResultDto` при неуспіху: `success: false`, `error` = текст, `roomCode`/`playerToken` = `null`, `role: "None"`, `state: null`.

| Ситуація | `error` |
| :--- | :--- |
| `playerName` після `Trim()` порожній або довший за 20 символів чи коротший за 2 | `Введіть ім'я (від 2 до 20 символів).` |
| `roomCode` після нормалізації не з 4 латинських літер A–Z | `Код кімнати — 4 латинські літери.` |
| Кімнати немає | `Кімнату не знайдено.` |
| `JoinRoom`: `Player2` уже є | `Кімната вже заповнена.` |
| `JoinRoom`: статус не `WaitingForPlayers` | `Гра в цій кімнаті вже почалася.` |
| `Reconnect`: токен не знайдено | `Сесію не знайдено.` |

---

## 3. Події сервера (Server → Client)

| Подія | Payload | Кому | Коли |
| :--- | :--- | :--- | :--- |
| `StateUpdated` | `RoomStateDto` | Уся група `roomCode` | Після `JoinRoom`, `Reconnect`, `PerformAction` (див. розділ 1), `OnDisconnectedAsync`, спрацювання таймера (`Lost`), `DevSetRoom`, `DevSetRemaining`. |
| `ActionFeedback` | `ActionFeedbackDto` | **Тільки партнеру** (`GroupExcept(roomCode, callerConnectionId)`) | Лише у двох випадках `R3_PRESS_LAUNCH`: (а) партнер натиснув «ПУСК» першим; (б) розсинхронізація й скидання натискань. Ініціатор подію не отримує — йому вистачає поверненого значення `PerformAction`. |

Події `PlayerConnectionChanged` **немає** — онлайн-статус партнера береться з `RoomStateDto.player1/player2.isConnected`.

---

## 4. DTO (camelCase у JSON)

### `JoinResultDto`
```json
{ "success": true, "error": null, "roomCode": "XMAS", "playerToken": "9f2c…", "role": "Player1", "state": { } }
```
`role`: `"None" | "Player1" | "Player2"`.

### `ActionFeedbackDto`
```json
{ "success": true, "message": "Гірлянда сяє! Шухляда каміна відчинилася.", "sound": "success" }
```
`sound`: `"click" | "success" | "error" | "victory" | "launch" | null`. Клієнт відтворює звук **лише** за цим полем (вибір звуку більше нічим не керується).

### `RoomStateDto`
| Поле | Тип | Опис |
| :--- | :--- | :--- |
| `roomCode` | `string` | 4 літери |
| `status` | `"WaitingForPlayers" \| "InProgress" \| "Won" \| "Lost"` | |
| `currentRoomIndex` | `1 \| 2 \| 3` | Поточна кімната |
| `remainingSeconds` | `int` | `WaitingForPlayers` → `RoundMinutes * 60` (1800); `InProgress` → `ceil(EndsAtUtc - UtcNow)`, не менше 0; `Won`/`Lost` → **заморожене** `ceil(EndsAtUtc - FinishedAtUtc)`, не менше 0 |
| `elapsedSeconds` | `int` | `WaitingForPlayers` → `0`; `InProgress` → `floor(UtcNow - StartedAtUtc)`; `Won`/`Lost` → **заморожене** `floor(FinishedAtUtc - StartedAtUtc)` |
| `player1` | `PlayerInfoDto \| null` | `{ "name": "…", "isConnected": true }` — без токенів і `connectionId` |
| `player2` | `PlayerInfoDto \| null` | те саме |
| `sharedNotes` | `string[]` | Спільна панель нотаток (без дублікатів) |
| `room1` | `Room1State` | Завжди присутній |
| `room2` | `Room2State` | Завжди присутній |
| `room3` | `Room3State` | Завжди присутній |

**Час після завершення гри не «тікає»:** `FinishedAtUtc` виставляється в момент переходу в `Won` (час натискання «ПУСК») або в `EndsAtUtc` при переході в `Lost`. Клієнт показує витрачений час із `elapsedSeconds`, а таймер HUD під час `InProgress` рахує локально (сервер не шле щосекундних оновлень).

Тривалість раунду зберігається в самій кімнаті (`GameRoom.RoundMinutes` — копія `GameOptions.RoundMinutes` на момент створення), тому `RoomStateProjector.ToDto(GameRoom, DateTime)` не залежить від DI: для `WaitingForPlayers` `remainingSeconds = RoundMinutes * 60`, а `JoinRoom` бере `EndsAtUtc = now + room.RoundMinutes`.

### `Room1State`
| Поле | Тип | Початкове | Опис |
| :--- | :--- | :--- | :--- |
| `garlandReference` | `string[]` | випадкові кольори (§6) | Еталонний порядок кольорів гірлянди для цієї кімнати (генерується на створення кімнати); дошка з малюнком (P2) рендериться з нього |
| `garlandSequence` | `string[]` | `[]` | Поточні натиснуті кольори (`"Red"`, `"Blue"`, `"Yellow"`, `"Green"`) |
| `isGarlandSolved` | `bool` | `false` | Гірлянду запалено |
| `isDrawerOpen` | `bool` | `false` | Шухляда каміна відкрита (ставить сервер разом з `isGarlandSolved`) |
| `radioFrequency` | `double` | `88.0` | Поточна частота |
| `radioTargetFrequency` | `double \| null` | `null` | Цільова частота (випадкова на кожну гру, §6). Сервер тримає її завжди; у DTO — `null` доки `isDrawerOpen == false`, після відкриття шухляди — значення |
| `isRadioSolved` | `bool` | `false` | Цільову частоту знайдено |
| `clockTime` | `string` | `"12:00"` | Останній виставлений час `"HH:mm"` |
| `clockTarget` | `string \| null` | `null` | Цільовий час курантів для цієї кімнати `"HH:mm"` (випадковий на кожну гру, §6). Сервер тримає його завжди; у DTO — `null` доки `isRadioSolved == false`, після вирішення радіо — значення (розкривається разом з нотаткою) |
| `isClockSolved` | `bool` | `false` | Годинник виставлено на цільовий час (`clockTarget`) |

### `Room2State`
| Поле | Тип | Початкове | Опис |
| :--- | :--- | :--- | :--- |
| `packedGiftsCount` | `int` | `0` | 0..3; водночас індекс поточного замовлення (`giftOrders[packedGiftsCount]`) |
| `isPackageSent` | `bool` | `false` | Капсулу відправлено пневмопоштою |
| `isPackageOpened` | `bool` | `false` | Капсулу відкрито P2 |
| `garageCode` | `string \| null` | `null` | Код від дверей гаража (4 випадкові цифри на кожну гру, §6). Сервер генерує на створення кімнати; у DTO — `null` доки `R2_OPEN_PACKAGE` не виконано, після — значення |
| `giftOrders` | `GiftOrder[]` | 3 записи | `{ "name", "weightKg", "ribbonColor", "stickerType" }` — замовлення конвеєра (вони ж — правильні відповіді) |
| `letterArchive` | `LetterEntry[]` | 8 записів | `{ "name", "ribbonColor", "stickerType" }` — каталог для `LetterArchiveModal` (3 реальні дитини + 5 додаткових) |

`ribbonColor`: `"Red" | "Gold" | "Green"`; `stickerType`: `"Snowflake" | "Star" | "Tree"`. Джерело — `Puzzles/GameRules.cs`, сервер віддає обидва списки в стані (клієнт нічого не дублює).

### `Room3State`
| Поле | Тип | Початкове | Опис |
| :--- | :--- | :--- | :--- |
| `generatorSwitches` | `bool[4]` | `[false,false,false,false]` | Тумблери 0..3 |
| `engineTemp` | `int` | `20` | °C, перераховується з тумблерів |
| `engineVoltage` | `int` | `110` | V, перераховується з тумблерів |
| `powerTempMin` / `powerTempMax` | `int` | межі варіанта кімнати (§6) | Зелена зона температури двигуна, включно |
| `powerVoltageMin` / `powerVoltageMax` | `int` | межі варіанта кімнати (§6) | Зелена зона напруги двигуна, включно |
| `isPowerBalanced` | `bool` | `false` | `powerTempMin <= engineTemp <= powerTempMax && powerVoltageMin <= engineVoltage <= powerVoltageMax` |
| `coordinatesCode` | `string` | випадковий «XX-NN-NN» (§6) | Код маршруту цієї кімнати. Завжди у стані — радар (P2) і панель приладів (P1) читають звідси |
| `enteredCoordinates` | `string` | `""` | Останній нормалізований код, введений P1 |
| `isCoordinatesSolved` | `bool` | `false` | Введено код маршруту цієї кімнати (`coordinatesCode`) |
| `player1LaunchPressed` | `bool` | `false` | P1 натиснув «ПУСК» і його натискання активне |
| `player2LaunchPressed` | `bool` | `false` | те саме для P2 |

Серверні поля `Player1LaunchAtUtc` / `Player2LaunchAtUtc` (`DateTime?`) у JSON **не серіалізуються** (`[JsonIgnore]`) — порівняння часу відбувається лише на сервері.

---

## 5. Дії кімнат (`PerformAction`)

> Правило §1.2 стосується **усіх трьох кімнат**: хендлер кожної кімнати перевіряє роль дії за колонкою «Роль» її таблиці; невідповідність → `{ success: false, message: "Ця дія недоступна для вашої ролі.", sound: null }`, стан не змінюється.

### Кімната 1 — Вітальня / Комора ельфів

| `actionType` | Роль | `payload` | Передумова | Ефект |
| :--- | :--- | :--- | :--- | :--- |
| `R1_PRESS_GARLAND_COLOR` | P1 | `{ "color": "Red" \| "Blue" \| "Yellow" \| "Green" }` | `!isGarlandSolved` | Додає колір у `garlandSequence`. На 5-му кліку: збіг із `garlandReference` кімнати → `isGarlandSolved = true`, `isDrawerOpen = true`; інакше `garlandSequence` очищається |
| `R1_RESET_GARLAND` | P1 | `{}` | `!isGarlandSolved` | Очищає `garlandSequence` |
| `R1_TUNE_RADIO` | P2 | `{ "frequency": number }` (88.0..100.0) | `isDrawerOpen` | Оновлює `radioFrequency`; якщо `abs(frequency − radioTargetFrequency) < 0.01` → `isRadioSolved = true`, додає нотатку `"Радіо {f} FM: куранти пробили {time}"` (`{f}` — цільова частота, формат `0.0`; `{time}` — `clockTarget` кімнати; якщо нотатки ще немає) |
| `R1_SET_CLOCK` | P1 | `{ "hour": int 0..23, "minute": int 0..59 }` | `isRadioSolved` | Оновлює `clockTime = "HH:mm"`; якщо `clockTime == clockTarget` кімнати → `isClockSolved = true`, `currentRoomIndex = 2` |

**Фідбек (ініціатору):**

| Дія | Ситуація | `success` | `message` | `sound` |
| :--- | :--- | :---: | :--- | :--- |
| `R1_PRESS_GARLAND_COLOR` | невідомий колір / не число | false | `Некоректні дані дії.` | null |
| | `isGarlandSolved` уже true | true | `Гірлянду вже запалено.` | null |
| | додано, довжина < 5 | true | `Лампочка засвітилася ({n}/5).` | `"click"` |
| | 5 кольорів, збіг | true | `Гірлянда сяє! Шухляда каміна відчинилася.` | `"success"` |
| | 5 кольорів, не збіг | false | `Гірлянда згасла, спробуйте інший порядок.` | `"error"` |
| `R1_RESET_GARLAND` | `isGarlandSolved` уже true | true | `Гірлянду вже запалено.` | null |
| | скинуто | true | `Послідовність скинуто.` | `"click"` |
| `R1_TUNE_RADIO` | частота поза 88..100 / не число | false | `Некоректні дані дії.` | null |
| | `!isDrawerOpen` (гейт: частоту продиктовує записка в шухляді) | false | `Спочатку знайдіть частоту в шухляді каміна.` | null |
| | `isRadioSolved` уже true | true | `Куранти пробили {time}.` | null |
| | влучення в цільову частоту | true | `Частота {f} FM! Куранти пробили {time}.` | `"success"` |
| | інша частота | false | `Лише шум ефіру…` | null |
| `R1_SET_CLOCK` | `isClockSolved` уже true | true | `Годинник уже показує {time}.` | null |
| | `!isRadioSolved` | false | `Спочатку дізнайтеся час із радіо.` | null |
| | некоректні `hour`/`minute` (не число або поза межами) | false | `Некоректні дані дії.` | null |
| | збіг із `clockTarget` кімнати | true | `Годинник пробив {time}! Двері до майстерні відчинено.` | `"success"` |
| | інший час | false | `Стрілки завмерли, але нічого не сталося.` | `"error"` |

### Кімната 2 — Майстерня іграшок

| `actionType` | Роль | `payload` | Передумова | Ефект |
| :--- | :--- | :--- | :--- | :--- |
| `R2_PACK_GIFT` | P1 | `{ "ribbonColor": "Red"\|"Gold"\|"Green", "stickerType": "Snowflake"\|"Star"\|"Tree" }` | `packedGiftsCount < 3` | Порівнює з `giftOrders[packedGiftsCount]`. Збіг → `packedGiftsCount++` |
| `R2_SEND_TUBE` | P1 | `{}` | `packedGiftsCount == 3 && !isPackageSent` | `isPackageSent = true` |
| `R2_OPEN_PACKAGE` | P2 | `{}` | `isPackageSent && !isPackageOpened` | `isPackageOpened = true`, додає нотатку `"Перфокарта з капсули: код від гаража {code}"` (`{code}` — `garageCode` кімнати) |
| `R2_UNLOCK_GARAGE` | P1 | `{ "code": string }` | `isPackageOpened` | `code.Trim() == garageCode` → `currentRoomIndex = 3` |

**Фідбек (ініціатору):**

| Дія | Ситуація | `success` | `message` | `sound` |
| :--- | :--- | :---: | :--- | :--- |
| `R2_PACK_GIFT` | невірні значення/поля | false | `Некоректні дані дії.` | null |
| | `packedGiftsCount == 3` | true | `Усі подарунки вже запаковано.` | null |
| | збіг | true | `Подарунок для {name} запаковано ({n}/3).` | `"success"` |
| | не збіг | false | `Брак пакування! Перевірте вимоги в листі дитини.` | `"error"` |
| `R2_SEND_TUBE` | уже відправлено | true | `Капсулу вже відправлено.` | null |
| | `< 3` подарунків | false | `Спочатку запакуйте всі 3 подарунки.` | `"error"` |
| | відправлено | true | `Капсулу відправлено пневмопоштою!` | `"success"` |
| `R2_OPEN_PACKAGE` | уже відкрито (повтор без звуку — текст той самий, що й перше відкриття) | true | `У капсулі перфокарта: код від гаража {code}.` | null |
| | `!isPackageSent` | false | `Капсула ще не надійшла.` | null |
| | відкрито | true | `У капсулі перфокарта: код від гаража {code}.` | `"success"` |
| `R2_UNLOCK_GARAGE` | код порожній | false | `Введіть код.` | null |
| | `!isPackageOpened` | false | `Замок не реагує. Схоже, потрібен код із капсули.` | null |
| | код кімнати (`garageCode`) | true | `Код прийнято! Двері гаража відчинено.` | `"success"` |
| | інший код | false | `Невірний код.` | `"error"` |

### Кімната 3 — Диспетчерська санчат

Вплив тумблерів (база: `temp = 20`, `voltage = 110`):

| `index` | Тумблер | Температура | Напруга |
| :---: | :---: | :---: | :---: |
| 0 | 1 | +35 | +60 |
| 1 | 2 | +25 | +40 |
| 2 | 3 | +15 | +30 |
| 3 | 4 | −10 | +20 |

`engineTemp` / `engineVoltage` завжди перераховуються з нуля: сума внесків усіх увімкнених тумблерів плюс база. Зелена зона — межі варіанта кімнати (`powerTempMin/Max`, `powerVoltageMin/Max`); варіант обирається випадково з колекції (§6, таблиця «Варіанти «зеленої зони» генератора») на створення кімнати. **Кожен варіант гарантує єдину валідну комбінацію серед усіх 16.** Після кожної зміни `isPowerBalanced = powerTempMin <= engineTemp <= powerTempMax && powerVoltageMin <= engineVoltage <= powerVoltageMax`.

| `actionType` | Роль | `payload` | Передумова | Ефект |
| :--- | :--- | :--- | :--- | :--- |
| `R3_TOGGLE_SWITCH` | P2 | `{ "index": 0..3 }` | — | Інвертує `generatorSwitches[index]`, перераховує показники й `isPowerBalanced` |
| `R3_SET_COORDINATES` | P1 | `{ "code": string }` | `isPowerBalanced` | Нормалізує код (верхній регістр, прибирає пробіли й дефіси) і пише в `enteredCoordinates`. Якщо нормалізований ввід дорівнює нормалізованому `coordinatesCode` кімнати → `isCoordinatesSolved = true` |
| `R3_PRESS_LAUNCH` | обидва | `{}` | `isPowerBalanced && isCoordinatesSolved` | Див. нижче |

**Фідбек `R3_TOGGLE_SWITCH` / `R3_SET_COORDINATES` (ініціатору):**

| Дія | Ситуація | `success` | `message` | `sound` |
| :--- | :--- | :---: | :--- | :--- |
| `R3_TOGGLE_SWITCH` | `index` поза 0..3 / не число | false | `Некоректні дані дії.` | null |
| | після перемикання `isPowerBalanced == true` | true | `Живлення в нормі! На радарі з'явився маршрут.` | `"success"` |
| | інакше | true | `Тумблер {index + 1} перемкнуто.` | `"click"` |
| `R3_SET_COORDINATES` | `isCoordinatesSolved` уже true | true | `Маршрут уже прокладено.` | null |
| | `!isPowerBalanced` | false | `Навігатор не реагує: немає живлення.` | null |
| | порожній код | false | `Введіть код маршруту.` | null |
| | збіг після нормалізації (форми як у прикладі формату коду: `NP-90-24`, `np9024`, `NP 90 24`…) | true | `Маршрут прокладено: {coordinatesCode}!` | `"success"` |
| | не збіг | false | `Маршрут не знайдено.` | `"error"` |

**`R3_PRESS_LAUNCH` — детально:**

1. `!isPowerBalanced` → ініціатору `{ false, "Пуск заблоковано: живлення не в нормі.", sound: null }`, стан не змінюється.
2. `!isCoordinatesSolved` → ініціатору `{ false, "Пуск заблоковано: маршрут не прокладено.", sound: null }`.
3. Інакше `now = UtcNow`, час ініціатора **перезаписується** на `now` (повторне натискання завжди оновлює власний час):
   - **у партнера часу немає** → ініціатору `{ true, "ПУСК активовано. Чекаємо на партнера…", sound: "launch" }`; партнеру подією `ActionFeedback`: `{ true, "Партнер натиснув ПУСК! Тисни зараз!", sound: "launch" }`.
   - **обидва є, `|own − partner| <= LaunchWindowSeconds`** (типово 3.0 с) → `status = Won`, `FinishedAtUtc = now`; ініціатору `{ true, "Синхронізація! Санчата злітають!", sound: "victory" }`. Партнеру подія **не надсилається** — він бачить `StateUpdated` зі статусом `Won` і екран перемоги. `StateUpdated` у цьому випадку розсилається всій групі (з `Won`).
   - **обидва є, різниця більша за вікно** → обидва часи скидаються в `null`; ініціатору `{ false, "Розсинхронізація! Натисніть ПУСК одночасно.", sound: "error" }`; партнеру подією `ActionFeedback` — той самий об'єкт.

---

## 6. Константи гри

| Що | Значення |
| :--- | :--- |
| Код кімнати | 4 літери з алфавіту `ABCDEFGHJKLMNPQRSTUVWXYZ` (без `I` та `O`), унікальність через `TryAdd` |
| Тривалість раунду | `GameOptions.RoundMinutes` = 30 хв (конфіг `Game:RoundMinutes`) |
| Вікно синхронізації «ПУСК» | `GameOptions.LaunchWindowSeconds` = 3.0 с (конфіг `Game:LaunchWindowSeconds`) |
| Час життя кімнати | `GameOptions.RoomTtlHours` = 2 год (конфіг `Game:RoomTtlHours`) |
| Еталон гірлянди | **Випадково на кожну гру:** 5 кольорів рівномірно з `["Red", "Blue", "Yellow", "Green"]` (1024 варіанти); у стані — `garlandReference` |
| Частота радіо | **Ціль випадкова на кожну гру:** рівномірно з сітки 88.5..100.0, крок 0.5 (24 значення; старт 88.0 виключено). Діапазон тюнінгу 88.0..100.0, крок 0.5 |
| Час годинника | **Випадково на кожну гру:** година 0..23 і хвилина з `{00, 15, 30, 45}` (96 варіантів); у DTO — `clockTarget`, лише після вирішення радіо |
| Код від гаража | **Випадково на кожну гру:** 4 цифри 1000–9999; у DTO — лише після відкриття капсули |
| Замовлення конвеєра | 1) Марта, 1.2 кг → `Green` / `Star`; 2) Максим, 3.5 кг → `Gold` / `Star`; 3) Тарас, 0.8 кг → `Red` / `Tree` |
| Каталог листів (8) | Марта — Green/Star, Максим — Gold/Star, Тарас — Red/Tree, Оленка — Red/Snowflake, Софійка — Green/Tree, Богдан — Gold/Snowflake, Даринка — Red/Star, Ілля — Green/Snowflake |
| Зелена зона генератора | **Варіант випадково на кожну гру** з колекції (таблиця нижче); кожен варіант — єдина валідна комбінація серед 16 |
| Код маршруту радара | **Випадково на кожну гру:** «XX-NN-NN» — 2 літери з алфавіту `ABCDEFGHJKLMNPQRSTUVWXYZ` і два числа 00–99 (формат як у `NP-90-24`); порівняння після нормалізації |
| Нотатки, які додає сервер | `"Радіо {f} FM: куранти пробили {time}"`, `"Перфокарта з капсули: код від гаража {code}"` (`{f}`/`{code}`/`{time}` — значення кімнати; `{time}` — `clockTarget` у форматі `"HH:mm"`) |

**Варіанти «зеленої зони» генератора (кімната 3).** Внески тумблерів фіксовані (таблиця вище §5); кожен варіант — бітова маска тумблерів (біт `i` — тумблер з індексом `i`, 0..3) і межі зони. Межі покриває шкала панелі приладів (0..100 °C / 0..260 V):

| № | Тумблери | Маска | Температура, °C | Напруга, V | Результат |
| :---: | :---: | :---: | :---: | :---: | :--- |
| 1 | 1, 2, 4 | `0b1011` | 70..80 | 220..240 | 70 °C / 230 V (класичний) |
| 2 | 1, 2, 3 | `0b0111` | 90..100 | 232..245 | 95 °C / 240 V |
| 3 | 1, 2, 3, 4 | `0b1111` | 82..90 | 243..260 | 85 °C / 260 V |
| 4 | 1, 2 | `0b0011` | 75..82 | 205..215 | 80 °C / 210 V |
| 5 | 1, 3, 4 | `0b1101` | 56..64 | 215..225 | 60 °C / 220 V |
| 6 | 2, 3, 4 | `0b1110` | 45..55 | 195..205 | 50 °C / 200 V |
| 7 | 1, 3 | `0b0101` | 65..75 | 195..205 | 70 °C / 200 V |
| 8 | 1, 4 | `0b1001` | 40..50 | 185..195 | 45 °C / 190 V |

Хендлери кімнат 1–2 не залежать від `GameOptions`, кімната 3 читає `LaunchWindowSeconds`.

---

## 7. Обов'язки клієнта

- `GameHubService` підключається до відносного `/hubs/game`; у dev працює через `proxy.conf.json` (див. Stage-02).
- **Таймер:** після кожного `StateUpdated` сервіс заново «заякорює» локальний відлік від `remainingSeconds` і `performance.now()`; щосекундне зменшення — лише поки `status === InProgress`. Сервер щосекундних подій не надсилає.
- **Фідбек:** результат `PerformAction` і подію `ActionFeedback` клієнт кладе в один сигнал `lastFeedback` → тост (3 с, новий фідбек перезапускає таймер тосту) + звук із поля `sound` (якщо не `null`) і кнопка Mute.
- **Перепідключення:** на `onreconnected` сервіс повторно викликає `Reconnect(roomCode, playerToken)` (SignalR-групи після розриву втрачаються); на `onreconnecting` — стан `'reconnecting'` + оверлей очікування; політика автоперепідключення — нескінченні спроби з бекофом.
- **Вихід:** `leaveRoom()` очищає `sessionStorage`, скидає сигнали й перезапускає з'єднання; сервер дізнається про вихід через `OnDisconnectedAsync`. Окремого серверного методу «вийти» немає.
- **Назви дій** на клієнті зберігаються в `src/app/core/models/action-types.ts` і мають збігатися з `Puzzles/ActionTypes.cs` символ у символ.
