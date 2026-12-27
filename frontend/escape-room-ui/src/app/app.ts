import { ChangeDetectionStrategy, Component, effect, inject, signal } from '@angular/core';
import { GameHubService } from './core/services/game-hub.service';
import { SoundService } from './core/services/sound.service';
import { GameContainerComponent } from './features/game/components/game-container/game-container.component';
import { LobbyComponent } from './features/lobby/lobby.component';

/**
 * Кореневий компонент: перемикання Лобі ↔ ігровий екран через @if (крок 2.5).
 * Ігровий екран — GameContainer (крок 3.4 Етапу 3): HUD, 2D-сцена з хотспотами,
 * тост фідбеку та модальна обгортка. Уся ігрова логика — у сигналах
 * GameHubService та компонентах features/game.
 *
 * Звук (крок 7.3 Етапу 7): effect на hub.lastFeedback() → SoundService
 * (фідбек-звук ЛИШЕ за полем sound, контракт §4/§7). Перемога — з дедуплікацією:
 * ініціатор ПУСК отримує victory-фідбек І StateUpdated(Won) одночасно, а
 * партнеру подію ActionFeedback НЕ надсилають (контракт §5) — тому effect на
 * статус грає victory лише, якщо прапорець не встановлений першим effect-ом.
 * Lost — БЕЗ звуку (у контракті немає відповідного значення sound).
 */
@Component({
  selector: 'app-root',
  templateUrl: './app.html',
  styleUrl: './app.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [LobbyComponent, GameContainerComponent],
})
export class App {
  protected readonly hub = inject(GameHubService);
  private readonly sound = inject(SoundService);

  /** Перемога для поточної гри уже зіграна (дедуплікація ініціатора ПУСК). */
  private readonly victoryPlayed = signal(false);

  constructor() {
    // Відновлення сесії після F5: start() + Reconnect, якщо сесія є в sessionStorage.
    void this.hub.tryRestoreSession();

    // Фідбек-звук: тост і звук живляться з одного сигналу lastFeedback
    // (результат PerformAction і подія ActionFeedback партнеру).
    effect(() => {
      const feedback = this.hub.lastFeedback();
      if (feedback === null) return;
      if (feedback.sound === 'victory') {
        if (this.victoryPlayed()) return;
        this.victoryPlayed.set(true);
      }
      this.sound.playForFeedback(feedback);
    });

    // Перехід статусу у Won: перемога для ПАРТНЕРА (йому подію ActionFeedback
    // не надсилають — він бачить StateUpdated). Ініціатора покриває прапорець
    // вище. При status !== 'Won' (нова гра, leaveRoom) — скидання.
    effect(() => {
      const status = this.hub.roomState()?.status;
      if (status !== 'Won') {
        this.victoryPlayed.set(false);
        return;
      }
      if (this.victoryPlayed()) return;
      this.victoryPlayed.set(true);
      this.sound.playVictory();
    });
  }
}
