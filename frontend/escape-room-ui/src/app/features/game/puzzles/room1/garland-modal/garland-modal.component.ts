import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ACTIONS } from '../../../../../core/models/action-types';
import { GarlandColor } from '../../../../../core/models/game.models';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/** Українські підписи кнопок кольорів (контракт §5: R1_PRESS_GARLAND_COLOR). */
const COLOR_LABELS: Record<GarlandColor, string> = {
  Red: 'Червоний',
  Blue: 'Синій',
  Yellow: 'Жовтий',
  Green: 'Зелений',
};

/**
 * Крапки кольорів — найближчі токени палітри @theme (night/pine/gold/berry);
 * для «Синього» додатковий ring — на темному фоні інакше погано видно.
 */
const COLOR_DOTS: Record<GarlandColor, string> = {
  Red: 'bg-berry-500',
  Blue: 'bg-night-700 ring-1 ring-snow-300/50',
  Yellow: 'bg-gold-400',
  Green: 'bg-pine-500',
};

/**
 * Модалка «Гірлянда» (Гравець 1, Етап 4C): 5 індикаторів поточного вводу
 * (room1.garlandSequence — крапки кольорів) + 4 кнопки кольорів + «Скинути».
 * Дії — лише через ACTIONS; фідбек автоматично йде через тост
 * (hub.performAction → lastFeedback). Дані — лише з hub.roomState().
 * Фокус-пастка — у PuzzleModalWrapper (своїх пасток тут НЕ створюємо).
 */
@Component({
  selector: 'app-garland-modal',
  templateUrl: './garland-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GarlandModalComponent {
  protected readonly hub = inject(GameHubService);

  /** Кнопки кольорів у порядку контракту (§6: еталон Red→Blue→Yellow→Green). */
  protected readonly colors: readonly GarlandColor[] = ['Red', 'Blue', 'Yellow', 'Green'];

  /** Слоти індикаторів — 5 (довжина еталона, контракт §6; лише відображення). */
  protected readonly slots = Array.from({ length: 5 }, (_, i) => i);

  private readonly room1 = computed(() => this.hub.roomState()?.room1 ?? null);

  /** Поточні натиснуті кольори (сервер очищає їх при хибному 5-му кліку). */
  protected readonly sequence = computed<GarlandColor[]>(() => this.room1()?.garlandSequence ?? []);

  /** Гірлянду запалено: кнопки вимкнено, стан «Гірлянда сяє!». */
  protected readonly isSolved = computed(() => this.room1()?.isGarlandSolved ?? false);

  protected label(color: GarlandColor): string {
    return COLOR_LABELS[color];
  }

  protected dotClass(color: GarlandColor): string {
    return COLOR_DOTS[color];
  }

  /** Колір i-го індикатора (undefined — слот порожній). */
  protected colorAt(index: number): GarlandColor | undefined {
    return this.sequence()[index];
  }

  protected press(color: GarlandColor): void {
    void this.hub.performAction(ACTIONS.R1_PRESS_GARLAND_COLOR, { color });
  }

  protected reset(): void {
    void this.hub.performAction(ACTIONS.R1_RESET_GARLAND, {});
  }
}
