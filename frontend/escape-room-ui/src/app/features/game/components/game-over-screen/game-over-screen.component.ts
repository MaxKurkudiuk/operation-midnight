import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { GameHubService } from '../../../../core/services/game-hub.service';
import { formatMMSS } from '../../../../core/utils/time';

/**
 * Екран завершення гри (Етап 6E, канон 6.3.5): самодостатній оверлей за
 * патерном feedback-toast — сам читає hub.roomState() і нічого не рендерить,
 * якщо статус не 'Won'/'Lost'. Won — святковий екран «Санчата злітають!» +
 * витрачений час із замороженого elapsedSeconds (контракт §4 — НЕ
 * 30:00 − remainingSeconds); Lost — «Куранти пробили північ, санчата не
 * встигли злетіти.». Обидві кнопки → hub.leaveRoom() (повернення в лобі;
 * на Lost нова кімната створюється заново в лобі). Оверлей накриває сцену:
 * fixed inset-0, z-40 (тост z-[60] — зверху; модалки при Won/Lost закриває
 * effect 4E — з z-50 конфлікту немає). Звуку немає (Етап 7).
 */
@Component({
  selector: 'app-game-over-screen',
  templateUrl: './game-over-screen.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GameOverScreenComponent {
  private readonly hub = inject(GameHubService);

  /** 'Won' | 'Lost' — або null (гра триває / немає стану): оверлей не рендериться. */
  protected readonly finishedStatus = computed<'Won' | 'Lost' | null>(() => {
    const status = this.hub.roomState()?.status;
    return status === 'Won' || status === 'Lost' ? status : null;
  });

  /** Витрачений час — із замороженого elapsedSeconds (контракт §4). */
  protected readonly elapsedLabel = computed(() =>
    formatMMSS(this.hub.roomState()?.elapsedSeconds ?? 0),
  );

  /** Повернення в лобі (контракт §7: leaveRoom чистить сесію і перезапускає
   *  з'єднання); на Lost гравці створюють нову кімнату заново. */
  protected backToLobby(): void {
    this.hub.leaveRoom();
  }
}
