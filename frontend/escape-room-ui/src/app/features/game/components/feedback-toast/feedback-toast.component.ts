import {
  ChangeDetectionStrategy,
  Component,
  OnDestroy,
  effect,
  inject,
  signal,
} from '@angular/core';
import { ActionFeedbackDto } from '../../../../core/models/game.models';
import { GameHubService } from '../../../../core/services/game-hub.service';

/** Тривалість показу тосту (мс) — 3 с (крок 3.4; контракт §7). */
const TOAST_DURATION_MS = 3000;

/**
 * Тост фідбеку (крок 3.4 Етапу 3): effect() на hub.lastFeedback() — якщо фідбек
 * є і message не порожній, показ знизу екрана 3 с (успіх — pine, помилка —
 * berry); новий фідбек перезапускає таймер; порожній message не показується.
 * Звук НЕ відтворюється: feedback.sound обробляє SoundService на Етапі 7.
 */
@Component({
  selector: 'app-feedback-toast',
  templateUrl: './feedback-toast.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FeedbackToastComponent implements OnDestroy {
  protected readonly hub = inject(GameHubService);

  /** Поточний фідбек для показу (null — тост не показано). */
  protected readonly toast = signal<ActionFeedbackDto | null>(null);

  private timerId: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    effect(() => {
      const feedback = this.hub.lastFeedback();
      if (feedback !== null && feedback.message.trim() !== '') {
        this.toast.set(feedback);
        this.restartTimer();
      } else {
        // Порожній/скинутий фідбек (напр. leaveRoom) — прибираємо тост одразу.
        this.dismiss();
      }
    });
  }

  ngOnDestroy(): void {
    this.clearTimer();
  }

  /** Новий фідбек перезапускає таймер (контракт §7). */
  private restartTimer(): void {
    this.clearTimer();
    this.timerId = setTimeout(() => this.dismiss(), TOAST_DURATION_MS);
  }

  private dismiss(): void {
    this.clearTimer();
    this.toast.set(null);
  }

  private clearTimer(): void {
    if (this.timerId !== null) {
      clearTimeout(this.timerId);
      this.timerId = null;
    }
  }
}
