/**
 * Назви дій PerformAction — дзеркало Docs/ActionContract.md §5.
 *
 * УВАГА: бекенд `Puzzles/ActionTypes.cs` ще НЕ існує (з'явиться на Етапі 4) —
 * зараз єдине джерело назв це контракт §5. Етап 4 звірить символ у символ
 * (AGENTS.md: «Назви дій — з src/app/core/models/action-types.ts»,
 *  ActionContract §7: мають збігатися з Puzzles/ActionTypes.cs).
 *
 * Рядкові літерали дій у компонентах заборонені — тільки цей об'єкт.
 */
export const ACTIONS = {
  // Кімната 1 — Вітальня / Комора ельфів
  R1_PRESS_GARLAND_COLOR: 'R1_PRESS_GARLAND_COLOR',
  R1_RESET_GARLAND: 'R1_RESET_GARLAND',
  R1_TUNE_RADIO: 'R1_TUNE_RADIO',
  R1_SET_CLOCK: 'R1_SET_CLOCK',

  // Кімната 2 — Майстерня іграшок
  R2_PACK_GIFT: 'R2_PACK_GIFT',
  R2_SEND_TUBE: 'R2_SEND_TUBE',
  R2_OPEN_PACKAGE: 'R2_OPEN_PACKAGE',
  R2_UNLOCK_GARAGE: 'R2_UNLOCK_GARAGE',

  // Кімната 3 — Диспетчерська санчат
  R3_TOGGLE_SWITCH: 'R3_TOGGLE_SWITCH',
  R3_SET_COORDINATES: 'R3_SET_COORDINATES',
  R3_PRESS_LAUNCH: 'R3_PRESS_LAUNCH',
} as const;
