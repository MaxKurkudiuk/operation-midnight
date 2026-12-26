import { ChangeDetectionStrategy, Component } from '@angular/core';
import { GarlandColor } from '../../../../../core/models/game.models';

/** Кулька малюнка: номер, колір, підпис (жіночий рід — «кулька») і центр у SVG. */
interface TreeBulb {
  readonly n: number;
  readonly color: GarlandColor;
  readonly label: string;
  readonly cx: number;
  readonly cy: number;
}

/**
 * Еталон порядку кольорів (контракт §6) — ЛИШЕ відображення для партнерів,
 * НЕ дублювання даних стану: жодних дій і жодного читання roomState().
 */
const TREE_BULBS: readonly TreeBulb[] = [
  { n: 1, color: 'Red', label: 'Червона', cx: 150, cy: 82 },
  { n: 2, color: 'Blue', label: 'Синя', cx: 126, cy: 132 },
  { n: 3, color: 'Yellow', label: 'Жовта', cx: 174, cy: 132 },
  { n: 4, color: 'Green', label: 'Зелена', cx: 116, cy: 176 },
  { n: 5, color: 'Red', label: 'Червона', cx: 184, cy: 176 },
];

/** Кольори кульок — токени палітри @theme (на паперовому фоні ring не потрібен). */
const BULB_FILL: Record<GarlandColor, string> = {
  Red: 'fill-berry-500',
  Blue: 'fill-night-700',
  Yellow: 'fill-gold-400',
  Green: 'fill-pine-500',
};

/** Номери на кульках: на жовтій — темні, на інших — світлі (контраст). */
const NUMBER_FILL: Record<GarlandColor, string> = {
  Red: 'fill-snow-100',
  Blue: 'fill-snow-100',
  Yellow: 'fill-night-900',
  Green: 'fill-snow-100',
};

/** Крапки легенди — та сама @theme-палітра. */
const BULB_DOTS: Record<GarlandColor, string> = {
  Red: 'bg-berry-500',
  Blue: 'bg-night-700',
  Yellow: 'bg-gold-400',
  Green: 'bg-pine-500',
};

/**
 * Модалка «Дошка з малюнком» (Гравець 2, Етап 4D): стилізований дитячий
 * малюнок ялинки (SVG) з пронумерованими кульками — еталон порядку кольорів
 * (контракт §6: «1: Червона, 2: Синя, 3: Жовта, 4: Зелена, 5: Червона»).
 * Лише відображення: жодних дій, жодних даних зі стану. Фокус-пастка —
 * у PuzzleModalWrapper (своїх пасток тут НЕ створюємо).
 */
@Component({
  selector: 'app-elf-board-modal',
  templateUrl: './elf-board-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ElfBoardModalComponent {
  /** Кульки в порядку номерів (координати — у константі, HTML декларативний). */
  protected readonly bulbs = TREE_BULBS;

  protected fillClass(color: GarlandColor): string {
    return BULB_FILL[color];
  }

  protected numberClass(color: GarlandColor): string {
    return NUMBER_FILL[color];
  }

  protected dotClass(color: GarlandColor): string {
    return BULB_DOTS[color];
  }
}
