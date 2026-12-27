import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/**
 * Модалка «Радар» (Гравець 2, Етап 6D): гейт (канон Етапу Б) —
 * !isPowerBalanced → «Немає живлення від генератора.»; інакше —
 * стилізований екран радара з кодом маршруту «NP-90-24» (константа
 * відображення з контракту §6 — у стані лише прапорець isPowerBalanced,
 * сервер код не передає; патерн перфокарти «2027» у
 * pneumatic-receive-modal) + підказка продиктувати код напарнику (його
 * P1 вводить на панелі приладів). Жодних дій (довідковий екран). Дані —
 * лише з hub.roomState(); фокус-пастка — у PuzzleModalWrapper.
 */
@Component({
  selector: 'app-weather-radar-modal',
  templateUrl: './weather-radar-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WeatherRadarModalComponent {
  protected readonly hub = inject(GameHubService);

  /** Живлення в нормі: гейт радара (контракт §5, канон Етапу Б). */
  protected readonly isPowerBalanced = computed(
    () => this.hub.roomState()?.room3?.isPowerBalanced ?? false,
  );
}
