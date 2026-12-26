import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { GameHubService } from './core/services/game-hub.service';

@Component({
  selector: 'app-root',
  templateUrl: './app.html',
  styleUrl: './app.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  protected readonly hub = inject(GameHubService);

  // temporary — MM:SS для заглушки частини B; повний рендеринг буде у частині C.
  protected readonly timeLabel = computed(() => formatMMSS(this.hub.remainingSeconds()));

  constructor() {
    // Відновлення сесії після F5: start() + Reconnect, якщо сесія є в sessionStorage.
    void this.hub.tryRestoreSession();
  }
}

/** temporary — форматування MM:SS; заміна — частина C. */
function formatMMSS(totalSeconds: number): string {
  const minutes = Math.floor(totalSeconds / 60);
  const seconds = totalSeconds % 60;
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
}
