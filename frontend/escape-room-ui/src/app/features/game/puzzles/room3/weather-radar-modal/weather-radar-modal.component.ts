import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/**
 * Модалка «Радар» (Гравець 2, Етап 6D): гейт (канон Етапу Б) —
 * !isPowerBalanced → «Немає живлення від генератора.»; інакше —
 * стилізований екран радара з кодом маршруту ЦІЄЇ кімнати
 * (room3.coordinatesCode — випадковий на кожну гру, §6; код завжди у
 * стані, сервер його передає) + підказка продиктувати код напарнику (його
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

  /** Код маршруту цієї кімнати зі стану («XX-NN-NN», §4/§6). */
  protected readonly routeCode = computed(() => this.hub.roomState()?.room3?.coordinatesCode ?? '');
}
