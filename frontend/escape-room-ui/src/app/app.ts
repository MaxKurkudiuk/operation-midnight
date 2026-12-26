import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { PlayerRole } from './core/models/game.models';
import { GameHubService } from './core/services/game-hub.service';
import { LobbyComponent } from './features/lobby/lobby.component';

/** Позначки ролей для ігрового екрана (крок 2.5). */
const ROLE_LABELS: Record<PlayerRole, string> = {
  None: '—',
  Player1: 'Гравець 1',
  Player2: 'Гравець 2',
};

@Component({
  selector: 'app-root',
  templateUrl: './app.html',
  styleUrl: './app.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [LobbyComponent],
})
export class App {
  protected readonly hub = inject(GameHubService);

  // ─── Ігровий екран (крок 2.5 — заглушка до Етапу 3) ──────────────────────────
  protected readonly timeLabel = computed(() => formatMMSS(this.hub.remainingSeconds()));

  protected readonly roleLabel = computed(() => ROLE_LABELS[this.hub.myRole()]);

  /** Моє ім'я: player1/player2 залежно від myRole(). */
  protected readonly myName = computed(() => {
    const state = this.hub.roomState();
    if (state === null) return '—';
    const me = this.hub.myRole() === 'Player2' ? state.player2 : state.player1;
    return me?.name ?? '—';
  });

  /** Ім'я партнера (протилежна роль). */
  protected readonly partnerName = computed(() => {
    const state = this.hub.roomState();
    if (state === null) return '—';
    const partner = this.hub.myRole() === 'Player2' ? state.player1 : state.player2;
    return partner?.name ?? '—';
  });

  /** Статус для Won/Lost (для InProgress — null: час тоді вже іде). */
  protected readonly finishedLabel = computed<string | null>(() => {
    switch (this.hub.roomState()?.status) {
      case 'Won':
        return 'Гру завершено: перемогу здобуто!';
      case 'Lost':
        return 'Гру завершено: час вийшов.';
      default:
        return null;
    }
  });

  /** Витрачений час після завершення — з elapsedSeconds (час заморожений, §4 контракту). */
  protected readonly elapsedLabel = computed(() =>
    formatMMSS(this.hub.roomState()?.elapsedSeconds ?? 0),
  );

  constructor() {
    // Відновлення сесії після F5: start() + Reconnect, якщо сесія є в sessionStorage.
    void this.hub.tryRestoreSession();
  }
}

/** Форматування MM:SS — таймер ігрового екрана (крок 2.5). */
function formatMMSS(totalSeconds: number): string {
  const minutes = Math.floor(totalSeconds / 60);
  const seconds = totalSeconds % 60;
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
}
