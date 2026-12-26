/**
 * Назви дій PerformAction — дзеркало Docs/ActionContract.md §5 та бекенд-реєстру
 * Puzzles/ActionTypes.cs. Звірку виконано на Етапі 4 (частину A) символ у символ:
 * усі 11 імен збігаються (контракт §7, AGENTS.md).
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
