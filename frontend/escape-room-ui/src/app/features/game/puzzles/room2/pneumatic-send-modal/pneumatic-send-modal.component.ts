import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ACTIONS } from '../../../../../core/models/action-types';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/**
 * Модалка «Труба пневмопошти» (Гравець 1, Етап 5C): кнопка «Відправити
 * капсулу» → R2_SEND_TUBE {}. Гейт (канон 5.3.2, контракт §5): при
 * packedGiftsCount < 3 кнопка ВИМКНЕНА + підказка (текст сервера
 * «Спочатку запакуйте всі 3 подарунки.»); при isPackageSent — стан
 * «Капсулу відправлено. Чекайте на партнера.» замість кнопки. Дані — лише
 * з hub.roomState(); фокус-пастка — у PuzzleModalWrapper.
 */
@Component({
  selector: 'app-pneumatic-send-modal',
  templateUrl: './pneumatic-send-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PneumaticSendModalComponent {
  protected readonly hub = inject(GameHubService);

  private readonly room2 = computed(() => this.hub.roomState()?.room2 ?? null);

  /** Упаковано подарунків (0..3). */
  protected readonly packed = computed(() => this.room2()?.packedGiftsCount ?? 0);

  /** Загальна кількість замовлень — зі стану (giftOrders.length). */
  protected readonly total = computed(() => this.room2()?.giftOrders.length ?? 0);

  /** Капсулу вже відправлено: замість кнопки — очікування партнера. */
  protected readonly isSent = computed(() => this.room2()?.isPackageSent ?? false);

  /** Гейт відправки: усі подарунки на конвеєрі (контракт §5: R2_SEND_TUBE). */
  protected readonly canSend = computed(() => this.total() > 0 && this.packed() >= this.total());

  /** R2_SEND_TUBE {}; фідбек сервера — через тост. */
  protected send(): void {
    void this.hub.performAction(ACTIONS.R2_SEND_TUBE, {});
  }
}
