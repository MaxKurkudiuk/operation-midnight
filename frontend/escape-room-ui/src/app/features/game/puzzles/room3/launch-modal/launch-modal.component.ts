import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ACTIONS } from '../../../../../core/models/action-types';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/**
 * Модалка «Кнопка ПУСК» (ОБИДВІ ролі, Етап 6C): велика кнопка «ПУСК» →
 * R3_PRESS_LAUNCH {}; ВИМКНЕНА, доки !(isPowerBalanced && isCoordinatesSolved)
 * (гейти контракту §5; сервер додатково перевіряє обидві), з переліком чого
 * бракує; індикатор «Партнер натиснув ПУСК» — для P1 це player2LaunchPressed,
 * для P2 — player1LaunchPressed (роль — hub.myRole()); підказка «Рахуйте
 * вголос: 1 — 2 — 3». Тост партнеру про ПУСК уже приходить через
 * ActionFeedback → lastFeedback (нічого підключати не треба); вікно
 * синхронізації рахує сервер (GameOptions.LaunchWindowSeconds). Дані — лише
 * з hub.roomState(); фокус-пастка — у PuzzleModalWrapper.
 */
@Component({
  selector: 'app-launch-modal',
  templateUrl: './launch-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LaunchModalComponent {
  protected readonly hub = inject(GameHubService);

  private readonly room3 = computed(() => this.hub.roomState()?.room3 ?? null);

  /** Гейт 1 (контракт §5): живлення в нормі. */
  protected readonly isPowerBalanced = computed(() => this.room3()?.isPowerBalanced ?? false);

  /** Гейт 2 (контракт §5): маршрут прокладено. */
  protected readonly isCoordinatesSolved = computed(() => this.room3()?.isCoordinatesSolved ?? false);

  /** «ПУСК» активна лише коли виконані ОБИДВА гейти. */
  protected readonly canLaunch = computed(
    () => this.isPowerBalanced() && this.isCoordinatesSolved(),
  );

  /** Натискання партнера: P1 дивиться player2LaunchPressed, P2 —
   *  player1LaunchPressed (роль — hub.myRole(); 'None' — defensively false). */
  protected readonly partnerPressed = computed(() => {
    const room3 = this.room3();
    if (room3 === null) return false;
    switch (this.hub.myRole()) {
      case 'Player1':
        return room3.player2LaunchPressed;
      case 'Player2':
        return room3.player1LaunchPressed;
      default:
        return false;
    }
  });

  /** R3_PRESS_LAUNCH {}; фідбек (у т.ч. розсинхрон) — через тост / подію
   *  ActionFeedback партнеру. */
  protected launch(): void {
    if (!this.canLaunch()) return; // defensively: кнопка вимкнена
    void this.hub.performAction(ACTIONS.R3_PRESS_LAUNCH, {});
  }
}
