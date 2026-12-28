import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { GarlandColor } from '../../../../../core/models/game.models';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/** Позиція кульки на малюнку: центр у SVG (фіксовані — змінюється лише колір). */
interface BulbPosition {
  readonly cx: number;
  readonly cy: number;
}

/** Кулька малюнка: номер, колір, підпис (жіночий рід — «кулька») і центр у SVG. */
interface TreeBulb {
  readonly n: number;
  readonly color: GarlandColor;
  readonly label: string;
  readonly cx: number;
  readonly cy: number;
}

/** Позиції кульок на малюнку — фіксовані; еталон кольорів — зі стану кімнати
 *  (room1.garlandReference, випадковий на кожну гру, §6). */
const BULB_POSITIONS: readonly BulbPosition[] = [
  { cx: 150, cy: 82 },
  { cx: 126, cy: 132 },
  { cx: 174, cy: 132 },
  { cx: 116, cy: 176 },
  { cx: 184, cy: 176 },
];

/** Колір → підпис легенди (§4: GarlandColor). */
const COLOR_LABEL: Record<GarlandColor, string> = {
  Red: 'Червона',
  Blue: 'Синя',
  Yellow: 'Жовта',
  Green: 'Зелена',
};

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
 * ЦІЄЇ кімнати (room1.garlandReference; еталон випадковий на кожну гру, §6).
 * Лише відображення стану: жодних дій. Фокус-пастка — у PuzzleModalWrapper
 * (своїх пасток тут НЕ створюємо).
 */
@Component({
  selector: 'app-elf-board-modal',
  templateUrl: './elf-board-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ElfBoardModalComponent {
  private readonly hub = inject(GameHubService);

  /** Кульки в порядку номерів: колір — з еталона кімнати, позиції фіксовані. */
  protected readonly bulbs = computed<TreeBulb[]>(() => {
    const reference = this.hub.roomState()?.room1.garlandReference ?? [];
    return reference.map((color, index) => ({
      n: index + 1,
      color,
      label: COLOR_LABEL[color],
      cx: BULB_POSITIONS[index]?.cx ?? 0,
      cy: BULB_POSITIONS[index]?.cy ?? 0,
    }));
  });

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
