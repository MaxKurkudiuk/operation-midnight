import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { ACTIONS } from '../../../../../core/models/action-types';
import { RibbonColor, StickerType } from '../../../../../core/models/game.models';
import { GameHubService } from '../../../../../core/services/game-hub.service';
import { RIBBON_DOTS, RIBBON_LABELS, STICKER_LABELS } from '../room2-labels';

/**
 * Модалка «Пульт конвеєра» (Гравець 1, Етап 5C): картка ПОТОЧНОГО замовлення
 * room2.giftOrders[room2.packedGiftsCount] (ім'я, вага, прогрес X / 3), вибір
 * банта і наліпки та кнопка «Запакувати» → R2_PACK_GIFT { ribbonColor,
 * stickerType }. Вимоги НЕ показуються — їх диктує партнер P2 з каталогу
 * листів (кооператив, канон 5.3.1). При packedGiftsCount === 3 — замість
 * форми стан «Усі подарунки запаковано». Дані — лише з hub.roomState()
 * (жодних дубльованих констант); дії — лише через ACTIONS. Фокус-пастка —
 * у PuzzleModalWrapper.
 */
@Component({
  selector: 'app-conveyor-modal',
  templateUrl: './conveyor-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConveyorModalComponent {
  protected readonly hub = inject(GameHubService);

  /** Кнопки бантів у порядку домену (контракт §6: Red/Gold/Green). */
  protected readonly ribbons: readonly RibbonColor[] = ['Red', 'Gold', 'Green'];

  /** Кнопки наліпок у порядку домену (контракт §6: Snowflake/Star/Tree). */
  protected readonly stickers: readonly StickerType[] = ['Snowflake', 'Star', 'Tree'];

  private readonly room2 = computed(() => this.hub.roomState()?.room2 ?? null);

  /** Упаковано подарунків (0..3; водночас індекс поточного замовлення). */
  protected readonly packed = computed(() => this.room2()?.packedGiftsCount ?? 0);

  /** Загальна кількість замовлень — зі стану (giftOrders.length). */
  protected readonly total = computed(() => this.room2()?.giftOrders.length ?? 0);

  /** Усі подарунки запаковано: замість форми — фінальний стан. */
  protected readonly isDone = computed(() => this.total() > 0 && this.packed() >= this.total());

  /** Поточне замовлення (null — немає стану або список порожній). */
  protected readonly order = computed(() => {
    const state = this.room2();
    return state === null ? null : (state.giftOrders[state.packedGiftsCount] ?? null);
  });

  /** Вага поточного замовлення: «1.2 кг» (toFixed(1), канон 5.3.1). */
  protected readonly weightLabel = computed(() => {
    const order = this.order();
    return order === null ? '' : `${order.weightKg.toFixed(1)} кг`;
  });

  // Вибір гравця (локальний стан форми; на сервер не надсилається, доки
  // не натиснено «Запакувати»).
  protected readonly selectedRibbon = signal<RibbonColor | null>(null);
  protected readonly selectedSticker = signal<StickerType | null>(null);

  /** «Запакувати» активна, лише коли обрано ОБИДВА значення (канон 5.3.1). */
  protected readonly canSubmit = computed(
    () => this.selectedRibbon() !== null && this.selectedSticker() !== null,
  );

  // При переході на нове замовлення (packedGiftsCount ЗМІНИВСЯ) вибір
  // скидається — інакше старі значення лишались би обраними для наступної
  // коробки. При хибній спробі (бранку) packedGiftsCount не змінюється —
  // вибір зберігається, гравець коригує лише потрібну кнопку.
  private lastPacked = -1;

  constructor() {
    effect(() => {
      const count = this.packed();
      if (count !== this.lastPacked) {
        this.lastPacked = count;
        this.selectedRibbon.set(null);
        this.selectedSticker.set(null);
      }
    });
  }

  protected ribbonLabel(ribbon: RibbonColor): string {
    return RIBBON_LABELS[ribbon];
  }

  protected ribbonDot(ribbon: RibbonColor): string {
    return RIBBON_DOTS[ribbon];
  }

  protected stickerLabel(sticker: StickerType): string {
    return STICKER_LABELS[sticker];
  }

  protected selectRibbon(ribbon: RibbonColor): void {
    this.selectedRibbon.set(ribbon);
  }

  protected selectSticker(sticker: StickerType): void {
    this.selectedSticker.set(sticker);
  }

  protected isSelectedRibbon(ribbon: RibbonColor): boolean {
    return this.selectedRibbon() === ribbon;
  }

  protected isSelectedSticker(sticker: StickerType): boolean {
    return this.selectedSticker() === sticker;
  }

  /** R2_PACK_GIFT { ribbonColor, stickerType }; фідбек — через тост. */
  protected pack(): void {
    const ribbon = this.selectedRibbon();
    const sticker = this.selectedSticker();
    if (ribbon === null || sticker === null) return; // defensively: кнопка вимкнена
    void this.hub.performAction(ACTIONS.R2_PACK_GIFT, {
      ribbonColor: ribbon,
      stickerType: sticker,
    });
  }
}
