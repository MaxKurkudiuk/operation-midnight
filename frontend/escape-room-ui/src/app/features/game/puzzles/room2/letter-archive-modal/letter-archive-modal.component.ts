import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RibbonColor, StickerType } from '../../../../../core/models/game.models';
import { GameHubService } from '../../../../../core/services/game-hub.service';
import { RIBBON_DOTS, RIBBON_LABELS, STICKER_LABELS } from '../room2-labels';

/**
 * Модалка «Каталог листів» (Гравець 2, Етап 5D): поле пошуку за іменем
 * (регістронезалежне — toLowerCase().includes; діакритики не потрібні) по
 * room2.letterArchive; картки: ім'я + вимоги (бант і наліпка українською
 * через RIBBON_LABELS/STICKER_LABELS, канон 5.3.4). Порожній пошук — усі
 * записи каталогу; жодних дій — вимоги партнер диктує P1 (кооператив).
 * Дані — лише з hub.roomState() (каталог — стан, не дублюємо); фокус-пастка —
 * у PuzzleModalWrapper.
 */
@Component({
  selector: 'app-letter-archive-modal',
  templateUrl: './letter-archive-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LetterArchiveModalComponent {
  protected readonly hub = inject(GameHubService);

  /** Запит пошуку (сигнал-стан; порожній — увесь каталог). */
  protected readonly search = signal('');

  /** Каталог листів — дані СТАНУ (8 записів, контракт §4/§6). */
  private readonly archive = computed(() => this.hub.roomState()?.room2.letterArchive ?? []);

  /** Фільтр за іменем: регістронезалежний includes; порожній запит — усі. */
  protected readonly visible = computed(() => {
    const query = this.search().toLowerCase();
    if (query === '') return this.archive();
    return this.archive().filter(entry => entry.name.toLowerCase().includes(query));
  });

  protected onSearchInput(event: Event): void {
    this.search.set((event.target as HTMLInputElement | null)?.value ?? '');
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
}
