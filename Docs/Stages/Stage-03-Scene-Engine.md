# Етап 3: Ігровий рушій 2D-сцени (Hotspots), HUD та модальна система

## Мета етапу
Побудувати універсальний візуальний каркас квест-кімнати: верхню панель статусу (HUD), адаптивну 16:9 сцену з відсотковими клікабельними зонами (`hotspots`) залежно від кімнати та ролі гравця, режим калібрування `?debug=true`, систему модальних вікон і тост фідбеку.

## Кроки реалізації

### Крок 3.1: Конфігурація хотспотів (`src/app/core/models/hotspot.models.ts`, `src/app/features/game/config/rooms.config.ts`)
1. Модель:
   ```typescript
   export interface Hotspot {
     id: string;          // Унікальний ключ, напр. 'room1-p1-garland'
     label: string;       // Підказка при наведенні, напр. 'Ялинка з гірляндою'
     x: number;           // Відступ зліва у % (0..100)
     y: number;           // Відступ зверху у % (0..100)
     width: number;       // Ширина у %
     height: number;      // Висота у %
     modalType: string;   // Ідентифікатор модального вікна
   }
   ```
   Прапорця `isSolved` у конфізі немає: стан вирішеності обчислюється з `RoomStateDto` у `RoomStageComponent` (мапа `hotspot.id → boolean`).
2. `rooms.config.ts` — для кожної пари `(roomIndex: 1|2|3, role: 'Player1'|'Player2')`:
   - шлях до фону `assets/rooms/room{N}-p{role}.webp` (поки — тимчасова SVG-заглушка рівно 16:9 або градієнтний плейсхолдер із підписами зон; на Етапі 7 замінюється на ілюстрації);
   - назву локації українською (напр., «Кімната 1: Вітальня біля каміна» / «Кімната 1: Комора ельфів»);
   - масив `Hotspot[]`:
     - Кімната 1: P1 — `garland` (гірлянда), `drawer` (шухляда каміна), `clock` (настінний годинник); P2 — `elf-board` (дошка з малюнком), `radio` (ретро-радіо).
     - Кімната 2: P1 — `conveyor` (пульт конвеєра), `pneumatic-send` (труба пневмопошти), `garage-door` (кодовий замок); P2 — `letter-archive` (каталог листів), `pneumatic-receive` (приймач пневмопошти).
     - Кімната 3: P1 — `sleigh-dashboard` (панель приладів і навігатор), `launch` (кнопка «ПУСК»); P2 — `power-generator` (щиток генератора), `weather-radar` (радар), `launch` (кнопка «ПУСК»).

### Крок 3.2: Верхня панель HUD (`src/app/features/game/components/hud-bar/hud-bar.component.ts`)
Компактна панель (`h-14`):
1. **Зліва:** назва поточної кімнати з конфігу + бейдж ролі («Гравець 1» / «Гравець 2»).
2. **По центру:** таймер `MM:SS` із `gameHub.remainingSeconds()` (локальний сигнал, не серверний push). При `< 300` сек — червоний і пульсує (з повагою до `prefers-reduced-motion`). Для `Won`/`Lost` показує заморожене значення.
3. **Справа:**
   - статус партнера: зелена крапка + ім'я, або червоний бейдж «Партнер відключився» (з `player1/player2.isConnected`);
   - кнопка «Спільні нотатки» — виїзна панель зі `sharedNotes`;
   - кнопка виходу з кімнати (з підтвердженням → `gameHub.leaveRoom()`). Кнопка Mute додається на Етапі 7.

### Крок 3.3: Компонент 2D-сцени (`src/app/features/game/components/room-stage/room-stage.component.ts`)
1. Контейнер сцени: `relative mx-auto overflow-hidden rounded-xl border border-slate-700 shadow-2xl` із inline-стилем `width: min(100%, calc((100vh - 4rem) * 16 / 9)); aspect-ratio: 16 / 9;` (або Tailwind `w-[min(100%,calc((100vh-4rem)*16/9))] aspect-video`). Не використовуй одночасно `aspect-video` і `max-h-*` — співвідношення сторін ламається.
2. Фон: `<img>` на весь контейнер `w-full h-full object-cover select-none pointer-events-none`. Усі фони — рівно 16:9, тому `object-cover` нічого не обрізає, а `%`-координати хотспотів збігаються з картинкою.
3. Хотспоти: `@for (spot of hotspots(); track spot.id)` — прозорі `<button type="button">` з `[style.left.%]`, `[style.top.%]`, `[style.width.%]`, `[style.height.%]`, `[attr.aria-label]="spot.label"`:
   - `hover`/`focus-visible`: `ring-2 ring-amber-400/80 bg-amber-400/15`; підпис `spot.label` показуй у фіксованому рядку під сценою (не біля курсора — щоб не перекривати модалки й працювало на touch);
   - якщо зона вирішена — маленька зелена галочка в куті;
   - клік емить `(selectHotspot)="openModal($event)"`.
4. **Режим калібрування `?debug=true`** (реалізується вже тут, використовується на Етапах 4–7): усі хотспоти отримують червону рамку, поруч виводяться `id` і `x/y/width/height` у `%`. Читання параметра — через `ActivatedRoute.snapshot.queryParamMap` або `location.search`.

### Крок 3.4: Модальна обгортка, тост і головний контейнер
1. **`PuzzleModalWrapperComponent`** (`components/puzzle-modal-wrapper/`): напівпрозорий backdrop (`backdrop-blur-sm`), картка по центру, заголовок, кнопка `✕`, закриття по `Esc`, фокус-пастка (фокус на перший інтерактивний елемент при відкритті й повернення на хотспот при закритті), `<ng-content>`, вихід `(closed)`.
2. **`FeedbackToastComponent`** (`components/feedback-toast/`): `effect()` на `gameHub.lastFeedback()`; показує повідомлення внизу екрана 3 секунди (зелене при `success: true`, червоне при `success: false`), новий фідбек перезапускає таймер; порожній `message` не показується. Звук тут не грає — звук прив'язується до `feedback.sound` у `SoundService` на Етапі 7.
3. **`GameContainerComponent`**: об'єднує `HudBar`, `RoomStage`, `FeedbackToast`, керує `activeModal = signal<{ modalType: string } | null>(null)` і рендерить модалку через `@switch` (на цьому етапі — по одній тестовій заглушці на `modalType`). При `status === 'Won' | 'Lost'` показує `GameOverScreenComponent` (повний функціонал — Етап 6).

## Критерій перевірки
1. `npx ng build` проходить без помилок.
2. На екрані відображається адаптивна сцена 16:9: при зміні розміру вікна пропорції зберігаються, хотспоти залишаються точно на своїх місцях.
3. `?debug=true` показує id і координати всіх зон; клік відкриває тестову модалку, `Esc` і `✕` закривають її з поверненням фокуса; таймер іде локально; тост відображає тестовий фідбек.
