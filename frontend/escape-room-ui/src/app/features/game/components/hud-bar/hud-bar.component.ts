import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { GameHubService } from '../../../../core/services/game-hub.service';
import { SoundService } from '../../../../core/services/sound.service';
import { formatMMSS } from '../../../../core/utils/time';
import { getScene } from '../../config/rooms.config';

/**
 * Верхня панель HUD (крок 3.2 Етапу 3): зліва — кімната і роль, по центру —
 * локальний таймер MM:SS, справа — статус партнера, Mute (крок 7.3 Етапу 7),
 * спільні нотатки та вихід. Уся гра-стан — лише через сигнали GameHubService.
 */
@Component({
  selector: 'app-hud-bar',
  templateUrl: './hud-bar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HudBarComponent {
  protected readonly hub = inject(GameHubService);
  protected readonly sound = inject(SoundService);

  // ─── Кімната і роль (зліва) ──────────────────────────────────────────────────

  /** Поточна сцена з rooms.config за currentRoomIndex + myRole(). */
  private readonly scene = computed(() => {
    const state = this.hub.roomState();
    const role = this.hub.myRole();
    if (state === null || role === 'None') return null;
    return getScene(state.currentRoomIndex, role);
  });

  protected readonly roomTitle = computed(() => this.scene()?.title ?? '—');

  protected readonly roleLabel = computed(() => {
    switch (this.hub.myRole()) {
      case 'Player1':
        return 'Гравець 1';
      case 'Player2':
        return 'Гравець 2';
      default:
        return '—';
    }
  });

  // ─── Таймер (по центру) ──────────────────────────────────────────────────────

  protected readonly timeLabel = computed(() => formatMMSS(this.hub.remainingSeconds()));

  /** Залишок < 300 с — червоний і пульсує (motion-safe). */
  protected readonly isTimeCritical = computed(() => this.hub.remainingSeconds() < 300);

  /** Класи таймера: WON/LOST уже віддають заморожене значення сервісу. */
  protected readonly timeClasses = computed(() =>
    this.isTimeCritical() ? 'text-berry-400 motion-safe:animate-pulse' : 'text-gold-400',
  );

  // ─── Партнер (справа) ────────────────────────────────────────────────────────

  /** Ім'я партнера — протилежна роль за myRole() (онлайн-статус — hub.isPartnerOnline). */
  protected readonly partnerName = computed(() => {
    const state = this.hub.roomState();
    if (state === null) return '—';
    const partner = this.hub.myRole() === 'Player2' ? state.player1 : state.player2;
    return partner?.name ?? '—';
  });

  // ─── Спільні нотатки (виїзна панель) ────────────────────────────────────────

  protected readonly notesOpen = signal(false);
  protected readonly sharedNotes = computed(() => this.hub.roomState()?.sharedNotes ?? []);

  protected toggleNotes(): void {
    this.notesOpen.update(open => !open);
  }

  // ─── Вихід ───────────────────────────────────────────────────────────────────

  /** Вихід з кімнати з підтвердженням (найпростіший варіант — confirm()). */
  protected exitWithConfirm(): void {
    if (confirm('Вийти з кімнати?')) this.hub.leaveRoom();
  }
}
