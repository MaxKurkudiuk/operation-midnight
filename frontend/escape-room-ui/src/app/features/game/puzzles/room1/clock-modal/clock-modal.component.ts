import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ACTIONS } from '../../../../../core/models/action-types';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/**
 * Модалка «Настінний годинник» (Гравець 1, Етап 4C): селект годин 00..23,
 * селект хвилин 00/15/30/45 і кнопка «Встановити стрілки» → R1_SET_CLOCK
 * з { hour, minute } — ЧИСЛАМИ (контракт §5). При !isRadioSolved — підказка
 * «Спочатку налаштуйте радіо» (кнопка лишається активною — сервер відхилить
 * канонічним текстом → тост). Поточний clockTime зі стану теж відображається.
 * Дані — лише з hub.roomState(). Фокус-пастка — у PuzzleModalWrapper.
 */
@Component({
  selector: 'app-clock-modal',
  templateUrl: './clock-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ClockModalComponent {
  protected readonly hub = inject(GameHubService);

  /** Години 00..23 (контракт §5: hour int 0..23). */
  protected readonly hours = Array.from({ length: 24 }, (_, i) => i);

  /** Хвилини — лише 00/15/30/45 (крок 4.3 Етапу 4). */
  protected readonly minutes = [0, 15, 30, 45];

  private readonly room1 = computed(() => this.hub.roomState()?.room1 ?? null);

  /** Радіо налаштовано: інакше — підказка (гейт однаково перевірить сервер). */
  protected readonly isRadioSolved = computed(() => this.room1()?.isRadioSolved ?? false);

  /** Поточний час «HH:mm» зі стану (початково "12:00"). */
  protected readonly clockTime = computed(() => this.room1()?.clockTime ?? '');

  // Компонент створюється щоразу при відкритті модалки, тож початкові
  // значення беремо з clockTime стану (один раз, у конструкторі).
  protected readonly selectedHour = signal(12);
  protected readonly selectedMinute = signal(0);

  constructor() {
    const [hour, minute] = (this.room1()?.clockTime ?? '12:00').split(':');
    this.selectedHour.set(this.clampHour(Number(hour)));
    this.selectedMinute.set(this.snapMinute(Number(minute)));
  }

  /** «07» замість «7» — для option-ів селектів. */
  protected pad(value: number): string {
    return value.toString().padStart(2, '0');
  }

  protected onHourChange(event: Event): void {
    this.selectedHour.set(this.clampHour(Number((event.target as HTMLSelectElement).value)));
  }

  protected onMinuteChange(event: Event): void {
    this.selectedMinute.set(Number((event.target as HTMLSelectElement).value));
  }

  /** Payload — ЧИСЛА, не рядки (контракт §5: hour/minute — int). */
  protected submit(): void {
    void this.hub.performAction(ACTIONS.R1_SET_CLOCK, {
      hour: this.selectedHour(),
      minute: this.selectedMinute(),
    });
  }

  private clampHour(value: number): number {
    return Number.isFinite(value) ? Math.min(23, Math.max(0, value)) : 12;
  }

  // Хвилини стану після хибної спроби можуть не бути серед опцій селекта
  // (напр. "07:23") — для початкового значення округлюємо до найближчих 00/15/30/45.
  private snapMinute(value: number): number {
    if (!Number.isFinite(value)) return 0;
    return Math.min(45, Math.max(0, Math.round(value / 15) * 15));
  }
}
