import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ACTIONS } from '../../../../../core/models/action-types';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/** Діапазон і крок частоти радіо (контракт §6: 88.0..100.0, крок 0.5). */
const MIN_FREQUENCY = 88.0;
const MAX_FREQUENCY = 100.0;
const STEP = 0.5;

/**
 * Модалка «Ретро-радіо» (Гравець 2, Етап 4D): кнопки «−0.5» / «+0.5» у
 * діапазоні 88.0..100.0 (на межах вимкнено), відображення поточної
 * radioFrequency («xx.x FM», toFixed(1)); при isRadioSolved — розшифроване
 * повідомлення «Куранти пробили {clockTarget}» (час — зі стану, випадковий
 * на кожну гру, §6). Гейт isDrawerOpen (контракт §5):
 * до відкритої шухляди — підказка «Спочатку знайдіть частоту в шухляді
 * каміна» (кнопки лишаються активними — сервер відхилить канонічним текстом
 * → тост, як у годинника). Дія R1_TUNE_RADIO { frequency }:
 * цільова частота = поточна ІЗ СТАНУ ± 0.5, округлена до 0.1 (безпека
 * плаваючої коми). Дані — лише з hub.roomState(). Фокус-пастка — у
 * PuzzleModalWrapper (своїх пасток тут НЕ створюємо).
 */
@Component({
  selector: 'app-radio-modal',
  templateUrl: './radio-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RadioModalComponent {
  protected readonly hub = inject(GameHubService);

  private readonly room1 = computed(() => this.hub.roomState()?.room1 ?? null);

  /** Поточна частота зі стану (початково 88.0). */
  protected readonly frequency = computed(() => this.room1()?.radioFrequency ?? MIN_FREQUENCY);

  /** Цільову частоту знайдено: показуємо розшифроване повідомлення. */
  protected readonly isSolved = computed(() => this.room1()?.isRadioSolved ?? false);

  /** Цільовий час курантів зі стану (після isRadioSolved завжди не null, §4). */
  protected readonly clockTarget = computed(() => this.room1()?.clockTarget ?? '');

  /** Шухляда відчинена: серверний гейт R1_TUNE_RADIO (контракт §5, isDrawerOpen). */
  protected readonly isDrawerOpen = computed(() => this.room1()?.isDrawerOpen ?? false);

  /** На межах діапазону кнопка вимкнена (частота кратна 0.5 — точна в double). */
  protected readonly canDecrease = computed(() => this.frequency() > MIN_FREQUENCY);
  protected readonly canIncrease = computed(() => this.frequency() < MAX_FREQUENCY);

  /** Формат відображення: «xx.x» (частота «FM» додається в шаблоні). */
  protected readonly frequencyLabel = computed(() => this.frequency().toFixed(1));

  /** Цільова частота: поточна ± крок, округлення до 0.1 + кламп по діапазону. */
  private target(delta: number): number {
    const raw = this.frequency() + delta * STEP;
    return Math.min(MAX_FREQUENCY, Math.max(MIN_FREQUENCY, Math.round(raw * 10) / 10));
  }

  /** R1_TUNE_RADIO: цільова частота рахується від стану, не від локального лічильника. */
  protected decrease(): void {
    void this.hub.performAction(ACTIONS.R1_TUNE_RADIO, { frequency: this.target(-1) });
  }

  protected increase(): void {
    void this.hub.performAction(ACTIONS.R1_TUNE_RADIO, { frequency: this.target(1) });
  }
}
