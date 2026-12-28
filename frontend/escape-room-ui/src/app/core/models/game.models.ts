/**
 * Дзеркальні TypeScript-типи до DTO з Docs/ActionContract.md §4.
 * JSON приходить у camelCase (System.Text.Json: CamelCase + JsonStringEnumConverter
 * на бекенді) — імена полів нижче ровно як у контракті.
 * Джерело істини — ActionContract.md; при зміні DTO спершу оновлюй контракт.
 */

// ─── Union-типи (enum-и серіалізуються рядками) ────────────────────────────────

/** Роль гравця в кімнаті (§2: role JoinResultDto). */
export type PlayerRole = 'None' | 'Player1' | 'Player2';

/** Статус кімнати (§4: RoomStateDto.status). */
export type GameStatus = 'WaitingForPlayers' | 'InProgress' | 'Won' | 'Lost';

/** Звук фідбеку (§4: ActionFeedbackDto.sound; null — без звуку). */
export type FeedbackSound = 'click' | 'success' | 'error' | 'victory' | 'launch';

/** Кольори лампочок гірлянди (§4: Room1State.garlandSequence/garlandReference; §6). */
export type GarlandColor = 'Red' | 'Blue' | 'Yellow' | 'Green';

/** Кольори бантків (§4: Room2State.giftOrders/letterArchive). */
export type RibbonColor = 'Red' | 'Gold' | 'Green';

/** Типи наліпок (§4: Room2State.giftOrders/letterArchive). */
export type StickerType = 'Snowflake' | 'Star' | 'Tree';

// ─── Спільні записи ────────────────────────────────────────────────────────────

/** Ім'я і онлайн-статус гравця (§4: PlayerInfoDto — без токенів і connectionId). */
export interface PlayerInfoDto {
  name: string;
  isConnected: boolean;
}

/** Замовлення конвеєра — водночас правильні відповіді (§4, §6). */
export interface GiftOrder {
  name: string;
  weightKg: number;
  ribbonColor: RibbonColor;
  stickerType: StickerType;
}

/** Запис каталогу листів для LetterArchiveModal (§4: 3 реальні дитини + 5 додаткових). */
export interface LetterEntry {
  name: string;
  ribbonColor: RibbonColor;
  stickerType: StickerType;
}

// ─── Стани кімнат (§4) ─────────────────────────────────────────────────────────

/** Кімната 1 — Вітальня / Комора ельфів. */
export interface Room1State {
  /** Еталонний порядок кольорів гірлянди для цієї кімнати (випадковий на
   *  кожну гру, §6); дошка з малюнком (P2) рендериться з нього. */
  garlandReference: GarlandColor[];
  /** Поточні натиснуті кольори гірлянди (початково []). */
  garlandSequence: GarlandColor[];
  /** Гірлянду запалено. */
  isGarlandSolved: boolean;
  /** Шухляда каміна відкрита (сервер ставить разом з isGarlandSolved). */
  isDrawerOpen: boolean;
  /** Поточна частота радіо (початково 88.0). */
  radioFrequency: number;
  /** Цільова частота (випадкова на кожну гру, §6). null доки
   *  isDrawerOpen == false; після відкриття шухляди — значення. */
  radioTargetFrequency: number | null;
  /** Цільову частоту знайдено. */
  isRadioSolved: boolean;
  /** Останній виставлений час "HH:mm" (початково "12:00"). */
  clockTime: string;
  /** Цільовий час курантів для цієї кімнати "HH:mm" (випадковий на кожну
   *  гру, §6: година 0..23, хвилина з чвертей). null доки isRadioSolved ==
   *  false; після вирішення радіо — значення (розкривається разом з нотаткою). */
  clockTarget: string | null;
  /** Годинник виставлено на цільовий час (clockTarget). */
  isClockSolved: boolean;
}

/** Кімната 2 — Майстерня іграшок. */
export interface Room2State {
  /** 0..3; водночас індекс поточного замовлення (giftOrders[packedGiftsCount]). */
  packedGiftsCount: number;
  /** Капсулу відправлено пневмопоштою. */
  isPackageSent: boolean;
  /** Капсулу відкрито P2. */
  isPackageOpened: boolean;
  /** Код від дверей гаража (4 випадкові цифри на кожну гру, §6). null доки
   *  R2_OPEN_PACKAGE не виконано; після — значення. */
  garageCode: string | null;
  /** Замовлення конвеєра (3 записи). */
  giftOrders: GiftOrder[];
  /** Каталог для LetterArchiveModal (8 записів). */
  letterArchive: LetterEntry[];
}

/** Кімната 3 — Диспетчерська санчат. */
export interface Room3State {
  /** Тумблери 0..3 (початково [false,false,false,false]). */
  generatorSwitches: boolean[];
  /** °C, перераховується з тумблерів (база 20). */
  engineTemp: number;
  /** V, перераховується з тумблерів (база 110). */
  engineVoltage: number;
  /** Межі «зеленої зони» температури двигуна, включно (варіант кімнати, §6). */
  powerTempMin: number;
  powerTempMax: number;
  /** Межі «зеленої зони» напруги двигуна, включно (варіант кімнати, §6). */
  powerVoltageMin: number;
  powerVoltageMax: number;
  /** powerTempMin <= engineTemp <= powerTempMax &&
   *  powerVoltageMin <= engineVoltage <= powerVoltageMax. */
  isPowerBalanced: boolean;
  /** Код маршруту цієї кімнати «XX-NN-NN» (випадковий на кожну гру, §6).
   *  Завжди у стані — радар (P2) і панель приладів (P1) читають звідси. */
  coordinatesCode: string;
  /** Останній нормалізований код, введений P1 (початково ""). */
  enteredCoordinates: string;
  /** Введено код маршруту цієї кімнати (coordinatesCode). */
  isCoordinatesSolved: boolean;
  /** P1 натиснув «ПУСК» і його натискання активне. */
  player1LaunchPressed: boolean;
  /** Те саме для P2. */
  player2LaunchPressed: boolean;
}

// ─── Кореневі DTO ──────────────────────────────────────────────────────────────

/** Повний знімок стану кімнати — payload події StateUpdated (§3, §4). */
export interface RoomStateDto {
  /** Код кімнати (4 літери). */
  roomCode: string;
  status: GameStatus;
  /** Поточна кімната (1..3). */
  currentRoomIndex: 1 | 2 | 3;
  /** WaitingForPlayers → RoundMinutes*60; InProgress → ceil(EndsAtUtc − UtcNow), ≥ 0;
   *  Won/Lost → заморожене ceil(EndsAtUtc − FinishedAtUtc), ≥ 0. */
  remainingSeconds: number;
  /** WaitingForPlayers → 0; InProgress → floor(UtcNow − StartedAtUtc);
   *  Won/Lost → заморожене floor(FinishedAtUtc − StartedAtUtc). */
  elapsedSeconds: number;
  /** PlayerInfoDto | null — null, поки гравець не приєднався. */
  player1: PlayerInfoDto | null;
  player2: PlayerInfoDto | null;
  /** Спільна панель нотаток (без дублікатів). */
  sharedNotes: string[];
  /** Усі три стани присутні завжди. */
  room1: Room1State;
  room2: Room2State;
  room3: Room3State;
}

/** Результат CreateRoom / JoinRoom / Reconnect (§2, §4).
 *  При неуспіху: success=false, error=текст, roomCode/playerToken=null,
 *  role='None', state=null. */
export interface JoinResultDto {
  success: boolean;
  error: string | null;
  roomCode: string | null;
  playerToken: string | null;
  role: PlayerRole;
  state: RoomStateDto | null;
}

/** Фідбек дії (§4): результат PerformAction ініціатору та подія ActionFeedback
 *  лише партнеру. Клієнт відтворює звук лише за полем sound (null — без звуку). */
export interface ActionFeedbackDto {
  success: boolean;
  message: string;
  sound: FeedbackSound | null;
}
