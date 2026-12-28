import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ACTIONS } from '../../../../../core/models/action-types';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/**
 * Модалка «Приймач пневмопошти» (Гравець 2, Етап 5D): !isPackageSent →
 * «Капсула ще в дорозі…»; isPackageSent && !isPackageOpened → кнопка
 * «Відкрити капсулу» → R2_OPEN_PACKAGE {}; isPackageOpened → перфокарта
 * з кодом з room2.garageCode (випадковий на кожну гру, §6; після відкриття
 * капсули сервер завжди його передає).
 * Дані — лише з hub.roomState(); фокус-пастка — у PuzzleModalWrapper.
 */
@Component({
  selector: 'app-pneumatic-receive-modal',
  templateUrl: './pneumatic-receive-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PneumaticReceiveModalComponent {
  protected readonly hub = inject(GameHubService);

  private readonly room2 = computed(() => this.hub.roomState()?.room2 ?? null);

  /** Капсулу відправив P1 (інакше — ще в дорозі, канон 5.3.5). */
  protected readonly isSent = computed(() => this.room2()?.isPackageSent ?? false);

  /** Капсулу вже відкрито: замість кнопки — перфокарта з кодом. */
  protected readonly isOpened = computed(() => this.room2()?.isPackageOpened ?? false);

  /** Код гаража зі стану (після R2_OPEN_PACKAGE завжди не null, §4). */
  protected readonly garageCode = computed(() => this.room2()?.garageCode ?? '');

  /** R2_OPEN_PACKAGE {}; фідбек сервера («У капсулі перфокарта: код від
   *  гаража {code}.») — через тост; нотатка з'являється в ОБОХ вікнах. */
  protected open(): void {
    void this.hub.performAction(ACTIONS.R2_OPEN_PACKAGE, {});
  }
}
