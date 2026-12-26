import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnDestroy,
  ViewChild,
  computed,
  inject,
  signal,
} from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { GameHubService } from '../../core/services/game-hub.service';

/** Вкладки форми входу. */
type LobbyTab = 'create' | 'join';

/** Стан підтвердження копіювання коду. */
type CopyState = 'idle' | 'copied' | 'selected';

/**
 * Локальні тексти валідації — точні дзеркала відповідей сервера
 * (Docs/ActionContract.md §2; в «ім'я» апостроф ASCII — як на бекенді),
 * щоб локальна помилка не відрізнялась від серверної.
 */
const NAME_ERROR_MESSAGE = "Введіть ім'я (від 2 до 20 символів).";
const CODE_ERROR_MESSAGE = 'Код кімнати — 4 латинські літери.';

/**
 * Лобі (крок 2.4): форма входу (ім'я + вкладки «Створити нову гру» /
 * «Приєднатися до партнера») або кімната очікування після створення
 * (великий код, копіювання, індикатор очікування, вихід).
 * Уся гра-стан — лише через сигнали GameHubService.
 */
@Component({
  selector: 'app-lobby',
  templateUrl: './lobby.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LobbyComponent implements OnDestroy {
  protected readonly hub = inject(GameHubService);
  private readonly document = inject(DOCUMENT);

  // ─── Стан форми входу ────────────────────────────────────────────────────────
  protected readonly tab = signal<LobbyTab>('create');
  protected readonly name = signal('');
  protected readonly nameError = signal<string | null>(null);
  protected readonly roomCode = signal('');
  protected readonly codeError = signal<string | null>(null);
  /** Локальний стан запиту — блокує кнопки на час create/join. */
  protected readonly loading = signal(false);

  /** Кнопки активні рівно коли з'єднання встановлено і немає активної заявки. */
  protected readonly canSubmit = computed(
    () => this.hub.connectionState() === 'connected' && !this.loading(),
  );

  // ─── Кімната очікування ──────────────────────────────────────────────────────
  protected readonly isWaiting = computed(
    () => this.hub.roomState()?.status === 'WaitingForPlayers',
  );
  protected readonly waitingCode = computed(
    () => this.hub.roomState()?.roomCode ?? '',
  );
  protected readonly copyState = signal<CopyState>('idle');
  private copyTimer: ReturnType<typeof setTimeout> | null = null;

  @ViewChild('roomCodeText')
  private readonly roomCodeText?: ElementRef<HTMLElement>;

  constructor() {
    // ?room=ABCD у URL — підставити код і одразу відкрити вкладку приєднання.
    const view = this.document.defaultView;
    const code = view ? new URLSearchParams(view.location.search).get('room') : null;
    if (code) {
      this.tab.set('join');
      this.roomCode.set(this.sanitizeCode(code));
    }
  }

  ngOnDestroy(): void {
    if (this.copyTimer !== null) clearTimeout(this.copyTimer);
  }

  // ─── Форма входу ─────────────────────────────────────────────────────────────

  protected selectTab(tab: LobbyTab): void {
    this.tab.set(tab);
    // Контекст вкладки змінився — застарілий банер серверної помилки прибираємо.
    this.hub.clearError();
  }

  protected onNameInput(event: Event): void {
    this.name.set((event.target as HTMLInputElement | null)?.value ?? '');
    this.nameError.set(null);
  }

  protected onCodeInput(event: Event): void {
    this.roomCode.set(this.sanitizeCode((event.target as HTMLInputElement | null)?.value ?? ''));
    this.codeError.set(null);
  }

  protected async submitCreate(): Promise<void> {
    if (!this.validateName()) return;
    await this.run(() => this.hub.createRoom(this.name().trim()));
  }

  protected async submitJoin(): Promise<void> {
    if (!this.validateName() || !this.validateCode()) return;
    await this.run(() => this.hub.joinRoom(this.roomCode(), this.name().trim()));
  }

  /** «Скасувати / Вийти»: leaveRoom() сам перезапускає з'єднання (крок 2.3). */
  protected cancel(): void {
    this.hub.leaveRoom();
  }

  // ─── Кімната очікування ──────────────────────────────────────────────────────

  /** Clipboard + «Скопійовано!»; якщо clipboard недоступний — виділити код. */
  protected async copyCode(): Promise<void> {
    const clipboard = this.document.defaultView?.navigator.clipboard;
    if (clipboard) {
      try {
        await clipboard.writeText(this.waitingCode());
        this.flashCopyState('copied');
        return;
      } catch {
        // Немає дозволу або сумісності — нижче fallback з виділенням.
      }
    }
    this.selectCodeForManualCopy();
  }

  // ─── Приватна логіка ─────────────────────────────────────────────────────────

  private async run(action: () => Promise<void>): Promise<void> {
    this.loading.set(true);
    try {
      await action();
    } finally {
      this.loading.set(false);
    }
  }

  private validateName(): boolean {
    const trimmed = this.name().trim();
    if (trimmed.length < 2 || trimmed.length > 20) {
      this.nameError.set(NAME_ERROR_MESSAGE);
      return false;
    }
    return true;
  }

  private validateCode(): boolean {
    if (!/^[A-Z]{4}$/.test(this.roomCode())) {
      this.codeError.set(CODE_ERROR_MESSAGE);
      return false;
    }
    return true;
  }

  /** Код кімнати: лише латинські A–Z, верхній регістр, максимум 4 символи. */
  private sanitizeCode(value: string): string {
    return value.toUpperCase().replace(/[^A-Z]/g, '').slice(0, 4);
  }

  private selectCodeForManualCopy(): void {
    const element = this.roomCodeText?.nativeElement;
    const view = this.document.defaultView;
    if (!element || !view) return;
    const range = this.document.createRange();
    range.selectNodeContents(element);
    const selection = view.getSelection();
    selection?.removeAllRanges();
    selection?.addRange(range);
    this.flashCopyState('selected');
  }

  private flashCopyState(state: CopyState): void {
    this.copyState.set(state);
    if (this.copyTimer !== null) clearTimeout(this.copyTimer);
    this.copyTimer = setTimeout(() => this.copyState.set('idle'), 2500);
  }
}
