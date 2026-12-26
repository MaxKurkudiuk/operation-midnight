import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { GameHubService } from './core/services/game-hub.service';
import { GameContainerComponent } from './features/game/components/game-container/game-container.component';
import { LobbyComponent } from './features/lobby/lobby.component';

/**
 * Кореневий компонент: перемикання Лобі ↔ ігровий екран через @if (крок 2.5).
 * Ігровий екран — GameContainer (крок 3.4 Етапу 3): HUD, 2D-сцена з хотспотами,
 * тост фідбеку та модальна обгортка. Уся ігрова логика — у сигналах
 * GameHubService та компонентах features/game.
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

  constructor() {
    // Відновлення сесії після F5: start() + Reconnect, якщо сесія є в sessionStorage.
    void this.hub.tryRestoreSession();
  }
}
