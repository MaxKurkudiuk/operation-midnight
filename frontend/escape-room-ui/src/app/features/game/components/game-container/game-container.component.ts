import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, signal } from '@angular/core';
import { ModalType } from '../../../../core/models/hotspot.models';
import { GameHubService } from '../../../../core/services/game-hub.service';
import { formatMMSS } from '../../../../core/utils/time';
import { getScene } from '../../config/rooms.config';
import { ClockModalComponent } from '../../puzzles/room1/clock-modal/clock-modal.component';
import { DrawerModalComponent } from '../../puzzles/room1/drawer-modal/drawer-modal.component';
import { ElfBoardModalComponent } from '../../puzzles/room1/elf-board-modal/elf-board-modal.component';
import { GarlandModalComponent } from '../../puzzles/room1/garland-modal/garland-modal.component';
import { RadioModalComponent } from '../../puzzles/room1/radio-modal/radio-modal.component';
import { ConveyorModalComponent } from '../../puzzles/room2/conveyor-modal/conveyor-modal.component';
import { GarageDoorModalComponent } from '../../puzzles/room2/garage-door-modal/garage-door-modal.component';
import { LetterArchiveModalComponent } from '../../puzzles/room2/letter-archive-modal/letter-archive-modal.component';
import { PneumaticReceiveModalComponent } from '../../puzzles/room2/pneumatic-receive-modal/pneumatic-receive-modal.component';
import { PneumaticSendModalComponent } from '../../puzzles/room2/pneumatic-send-modal/pneumatic-send-modal.component';
import { GeneratorModalComponent } from '../../puzzles/room3/generator-modal/generator-modal.component';
import { LaunchModalComponent } from '../../puzzles/room3/launch-modal/launch-modal.component';
import { SleighDashboardModalComponent } from '../../puzzles/room3/sleigh-dashboard-modal/sleigh-dashboard-modal.component';
import { WeatherRadarModalComponent } from '../../puzzles/room3/weather-radar-modal/weather-radar-modal.component';
import { FeedbackToastComponent } from '../feedback-toast/feedback-toast.component';
import { HudBarComponent } from '../hud-bar/hud-bar.component';
import { PuzzleModalWrapperComponent } from '../puzzle-modal-wrapper/puzzle-modal-wrapper.component';
import { RoomStageComponent } from '../room-stage/room-stage.component';

/**
 * Головний контейнер ігрового екрана (крок 3.4 Етапу 3, крок 4.3 Етапу 4,
 * інтеграція Етапу 4 — частина E): об'єднує HUD-панель, 2D-сцену з хотспотами
 * та тост фідбеку; тримає activeModal і рендерить модалку відповідного типу.
 * Усі 5 модалок Кімнати 1 підключено (4C: garland/drawer/clock; 4D:
 * elf-board/radio) + 5 модалок Кімнати 2 (5C: P1 conveyor/pneumatic-send/
 * garage-door; 5D: P2 letter-archive/pneumatic-receive) + 4 модалки Кімнати 3
 * (6C: P1 sleigh-dashboard, launch — обидві ролі; 6D: P2 generator/
 * weather-radar) — усі 14 типів ModalType мають реальні модалки;
 * @default — safety net.
 * Застаріла модалка закривається при зміні кімнати або завершенні гри (4E).
 * У режимі ?debug=true — два тестові тригери (тост і модалка).
 * Жодного звуку (Етап 7).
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
    GarlandModalComponent,
    DrawerModalComponent,
    ClockModalComponent,
    ElfBoardModalComponent,
    RadioModalComponent,
    ConveyorModalComponent,
    PneumaticSendModalComponent,
    GarageDoorModalComponent,
    LetterArchiveModalComponent,
    PneumaticReceiveModalComponent,
    SleighDashboardModalComponent,
    LaunchModalComponent,
    GeneratorModalComponent,
    WeatherRadarModalComponent,
  ],
})
export class GameContainerComponent {
  protected readonly hub = inject(GameHubService);
  private readonly document = inject(DOCUMENT);

  /** Режим калібрування/тесту ?debug=true (як у RoomStageComponent). */
  protected readonly isDebug: boolean;

  /** Поточна модалка (null — немає). Реальні: усі 14 типів ModalType —
   *  5 модалок Кімнати 1 (4C–4D) + 5 модалок Кімнати 2 (5C–5D) + 4 модалки
   *  Кімнати 3 (6C–6D). */
  protected readonly activeModal = signal<ModalType | null>(null);

  /** Останній побачений індекс кімнати — для виявлення зміни кімнати (4E). */
  private lastRoomIndex = 1;

  constructor() {
    const view = this.document.defaultView;
    this.isDebug = view !== null && new URLSearchParams(view.location.search).get('debug') === 'true';

    // Скидання застарілої модалки при зміні кімнати/стану (Етап 4E, універсальне
    // для всіх переходів): якщо currentRoomIndex ЗМІНИВСЯ (переходи відбуваються
    // просто під час гри — isClockSolved → Кімната 2, R2_UNLOCK_GARAGE → Кімната 3)
    // або status !== 'InProgress' (у т.ч. null після leaveRoom) — активну модалку
    // закрито. Інакше модалка попередньої кімнати лишилась би відкритою поверх
    // наступної.
    effect(() => {
      const state = this.hub.roomState();
      if (state === null || state.status !== 'InProgress' || state.currentRoomIndex !== this.lastRoomIndex) {
        this.activeModal.set(null);
      }
      this.lastRoomIndex = state?.currentRoomIndex ?? 1;
    });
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

  /**
   * Заголовок модалки: label відповідного хотспота з поточної сцени
   * (getScene(currentRoomIndex, myRole) + пошук за modalType); якщо не
   * знайдено — сам тип. Жодного дублювання label-ів з rooms.config.
   */
  protected readonly modalTitle = computed(() => {
    const type = this.activeModal();
    if (type === null) return '';
    const state = this.hub.roomState();
    const role = this.hub.myRole();
    if (state !== null && role !== 'None') {
      const label = getScene(state.currentRoomIndex, role).hotspots
        .find(spot => spot.modalType === type)?.label;
      if (label !== undefined) return label;
    }
    return type;
  });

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
