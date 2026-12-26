/**
 * Моделі інтерактивних зон 2D-сцени (крок 3.1 Етапу 3).
 * Джерело — Docs/Stages/Stage-03-Scene-Engine.md §3.1; перелік зон для 6 пар
 * кімната/роль — у features/game/config/rooms.config.ts.
 * Прапорця isSolved у конфізі НЕМАЄ: вирішеність зони обчислюється з
 * RoomStateDto у RoomStageComponent (мапа hotspot.id → boolean).
 */

/** Роль для конфігурації сцен (без 'None' — сцена потрібна лише гравцям). */
export type SceneRole = 'Player1' | 'Player2';

/**
 * Ідентифікатор модального вікна (kebab-case; самі модалки — Етапи 4–6).
 * У канонічному плані Hotspot.modalType — string; тут вужчий union-тип
 * (14 ідентифікаторів) як уточнення контракту.
 */
export type ModalType =
  | 'garland'
  | 'drawer'
  | 'clock'
  | 'elf-board'
  | 'radio'
  | 'conveyor'
  | 'pneumatic-send'
  | 'garage-door'
  | 'letter-archive'
  | 'pneumatic-receive'
  | 'sleigh-dashboard'
  | 'generator'
  | 'weather-radar'
  | 'launch';

/**
 * Кликабельна зона сцени. Координати — відсотки 0..100 відносно контейнера
 * 16:9 (збігаються з фоном рівно 16:9). Зони не перекриваються.
 */
export interface Hotspot {
  /** Унікальний ключ за шаблоном room{N}-p{1|2}-{зона} (напр. 'room1-p1-garland'). */
  id: string;
  /** Підказка українською (напр. 'Ялинка з гірляндою'). */
  label: string;
  /** Відступ зліва у % (0..100). */
  x: number;
  /** Відступ зверху у % (0..100). */
  y: number;
  /** Ширина у % (0..100). */
  width: number;
  /** Висота у % (0..100). */
  height: number;
  /** Ідентифікатор модального вікна, що відкривається кліком по зоні. */
  modalType: ModalType;
}

/** Конфігурація сцени однієї кімнати для однієї ролі. */
export interface RoomSceneConfig {
  /** Шлях до фону рівно 16:9 (тимчасові SVG-заглушки; Етап 7 — ілюстрації). */
  background: string;
  /** Назва локації українською (напр. «Кімната 1: Вітальня біля каміна»). */
  title: string;
  /** Хотспоти зони (у межах 0..100, без перекриттів). */
  hotspots: Hotspot[];
}
