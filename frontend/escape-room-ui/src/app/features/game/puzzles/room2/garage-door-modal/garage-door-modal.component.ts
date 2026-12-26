import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ACTIONS } from '../../../../../core/models/action-types';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/**
 * Модалка «Кодовий замок» (Гравець 1, Етап 5C): дисплей 4-значного коду +
 * цифрова клавіатура 0–9 і ⌫; кнопка «Ввести код» → R2_UNLOCK_GARAGE
 * { code }. Гейт (канон 5.3.3, контракт §5): при !isPackageOpened —
 * підказка «Замок не реагує. Схоже, потрібен код із капсули.» і клавіатура
 * ВИМКНЕНА. Валідацію порожнього/хибного коду НЕ дублюємо — сервер
 * відповість канонічним текстом → тост. Дані — лише з hub.roomState();
 * фокус-пастка — у PuzzleModalWrapper.
 */
@Component({
  selector: 'app-garage-door-modal',
  templateUrl: './garage-door-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GarageDoorModalComponent {
  protected readonly hub = inject(GameHubService);

  /** Цифри клавіатури 0–9 (канон 5.3.3). */
  protected readonly digits = Array.from({ length: 10 }, (_, i) => i);

  /** Слоти дисплея — максимум 4 цифри (код від гаража, контракт §6). */
  protected readonly slots = Array.from({ length: 4 }, (_, i) => i);

  private readonly room2 = computed(() => this.hub.roomState()?.room2 ?? null);

  /** Капсулу відкрив P2: замок реагує лише на код із перфокарти (гейт §5). */
  protected readonly isUnlocked = computed(() => this.room2()?.isPackageOpened ?? false);

  /** Введений з клавіатури код (сигнал-стан; максимум 4 цифри). */
  protected readonly code = signal('');

  /** Цифра i-го слота дисплея (undefined — слот порожній). */
  protected digitAt(index: number): string | undefined {
    return this.code()[index];
  }

  protected pressDigit(digit: number): void {
    this.code.update(value => (value.length < this.slots.length ? value + digit : value));
  }

  protected backspace(): void {
    this.code.update(value => value.slice(0, -1));
  }

  /** R2_UNLOCK_GARAGE { code }; фідбек сервера — через тост. */
  protected submit(): void {
    void this.hub.performAction(ACTIONS.R2_UNLOCK_GARAGE, { code: this.code() });
  }
}
