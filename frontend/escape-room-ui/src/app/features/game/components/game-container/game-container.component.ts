import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ModalType } from '../../../../core/models/hotspot.models';
import { GameHubService } from '../../../../core/services/game-hub.service';
import { formatMMSS } from '../../../../core/utils/time';
import { FeedbackToastComponent } from '../feedback-toast/feedback-toast.component';
import { HudBarComponent } from '../hud-bar/hud-bar.component';
import { PuzzleModalWrapperComponent } from '../puzzle-modal-wrapper/puzzle-modal-wrapper.component';
import { RoomStageComponent } from '../room-stage/room-stage.component';

/**
 * Головний контейнер ігрового екрана (крок 3.4 Етапу 3): об'єднує HUD-панель,
 * 2D-сцену з хотспотами та тост фідбеку; тримає activeModal і рендерить ОДНУ
 * універсальну тестову модалку (реальні модалки — Етапи 4–6). У режимі
 * ?debug=true — два тестові тригери (тост і модалка) для перевірки без дій
 * гравця. Жодних дій (ACTIONS) і звуку (Етап 7).
 */
@Component({
  selector: 'app-game-container',
  templateUrl: './game-container.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    HudBarComponent,
    RoomStageComponent,
    FeedbackToastComponent,
    PuzzleModalWrapperComponent,
  ],
})
export class GameContainerComponent {
  protected readonly hub = inject(GameHubService);
  private readonly document = inject(DOCUMENT);

  /** Режим калібрування/тесту ?debug=true (як у RoomStageComponent). */
  protected readonly isDebug: boolean;

  /** Поточна модалка (null — немає). Реальні модалки — Етапи 4–6. */
  protected readonly activeModal = signal<ModalType | null>(null);

  constructor() {
    const view = this.document.defaultView;
    this.isDebug = view !== null && new URLSearchParams(view.location.search).get('debug') === 'true';
  }

  // ─── Модалки ──────────────────────────────────────────────────────────────────

  /** Клік по хотспоту сцени: відкрити модалку відповідного типу. */
  protected openModal(type: ModalType): void {
    this.activeModal.set(type);
  }

  /** Закриття модалки (Esc/✕ через (closed) PuzzleModalWrapperComponent). */
  protected closeModal(): void {
    this.activeModal.set(null);
  }

  /** Заголовок тестової модалки: «Тестова модалка: {modalType}». */
  protected testModalTitle(): string {
    return 'Тестова модалка: ' + (this.activeModal() ?? '');
  }

  // ─── Кінець гри (мінімальний блок; повний GameOverScreen — Етап 6) ───────────

  /** 'Won' | 'Lost' — або null, якщо гра ще триває. */
  protected readonly finishedStatus = computed<'Won' | 'Lost' | null>(() => {
    const status = this.hub.roomState()?.status;
    return status === 'Won' || status === 'Lost' ? status : null;
  });

  protected readonly finishedLabel = computed(() => {
    switch (this.finishedStatus()) {
      case 'Won':
        return 'Гру завершено: перемогу здобуто!';
      case 'Lost':
        return 'Гру завершено: час вийшов.';
      default:
        return '';
    }
  });

  /** Витрачений час — з elapsedSeconds (час заморожений на сервері, контракт §4). */
  protected readonly elapsedLabel = computed(() =>
    formatMMSS(this.hub.roomState()?.elapsedSeconds ?? 0),
  );

  // ─── Тестові тригери ?debug=true ─────────────────────────────────────────────

  /** «Тестовий тост»: тестовий ActionFeedbackDto кладе в hub.lastFeedback. */
  protected showTestToast(): void {
    this.hub.setDebugFeedback();
  }

  /** «Тестова модалка»: ставить довільний modalType для перевірки обгортки. */
  protected showTestModal(): void {
    this.activeModal.set('launch');
  }
}
