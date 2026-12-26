import { RibbonColor, StickerType } from '../../../../core/models/game.models';

/**
 * Спільні українські підписи UI для модалок Кімнати 2 (канон 5.3.4 — мапа
 * «спільна для UI»): конвеєр (P1) і каталог листів (P2, частина D)
 * показують банти/наліпки однаковими назвами. Значення — домени контракту
 * §6 (Red/Gold/Green; Snowflake/Star/Tree); самі дані замовлень/каталогу
 * клієнт не дублює — вони приходить зі стану (giftOrders/letterArchive).
 */

/** Українські назви бантів (канон 5.3.4). */
export const RIBBON_LABELS: Record<RibbonColor, string> = {
  Red: 'Червоний',
  Gold: 'Золотий',
  Green: 'Зелений',
};

/** Українські назви наліпок (канон 5.3.4). */
export const STICKER_LABELS: Record<StickerType, string> = {
  Snowflake: 'Сніжинка',
  Star: 'Зірка',
  Tree: 'Ялинка',
};

/**
 * Класи крапок бантів — токени палітри @theme (berry/gold/pine), як dotClass
 * у garland-modal Кімнати 1.
 */
export const RIBBON_DOTS: Record<RibbonColor, string> = {
  Red: 'bg-berry-500',
  Gold: 'bg-gold-400',
  Green: 'bg-pine-500',
};
