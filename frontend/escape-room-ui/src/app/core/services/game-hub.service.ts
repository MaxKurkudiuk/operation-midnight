import { Injectable, computed, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import {
  ActionFeedbackDto,
  JoinResultDto,
  PlayerRole,
  RoomStateDto,
} from '../models/game.models';

/** Ключі сесії в sessionStorage (Stage-02 крок 2.3). */
const SESSION_ROOM_CODE_KEY = 'om.roomCode';
const SESSION_PLAYER_TOKEN_KEY = 'om.playerToken';

/** Канонічний текст мережевої помилки (Stage-02 крок 2.3; апостроф — U+2019). */
const CONNECTION_ERROR_MESSAGE = 'Помилка з’єднання. Спробуйте ще раз.';

/**
 * Сервіс зв'язку з GameHub: відносний '/hubs/game' (у dev — через proxy.conf.json),
 * нескінченний reconnect із бекофом, відновлення сесії після F5 та локальний
 * таймер раунду. Тости/звук не будуються (Етапи 3 і 7) — лише сигнали.
 */
@Injectable({ providedIn: 'root' })
export class GameHubService {
  // ─── Сигнали стану ───────────────────────────────────────────────────────────
  readonly connectionState = signal<'disconnected' | 'connecting' | 'connected' | 'reconnecting'>('disconnected');
  readonly roomState = signal<RoomStateDto | null>(null);
  readonly myRole = signal<PlayerRole>('None');
  readonly lastFeedback = signal<ActionFeedbackDto | null>(null);
  readonly errorMessage = signal<string | null>(null);

  // ─── Локальний таймер ────────────────────────────────────────────────────────
  // performance.now() НЕ реактивний, тому computed читає сигнал tick.
  private readonly anchor = signal({ base: 0, at: 0, running: false });
  private readonly tick = signal(0);

  readonly remainingSeconds = computed(() => {
    this.tick(); // ОБОВ'ЯЗКОВО: без цього computed не перерахується
    const a = this.anchor();
    if (!a.running) return a.base;
    return Math.max(0, Math.round(a.base - (performance.now() - a.at) / 1000));
  });

  /** Сесія є і гра вже не в очікуванні другого гравця. */
  readonly isInGame = computed(() => {
    const state = this.roomState();
    return state !== null && state.status !== 'WaitingForPlayers';
  });

  /** Онлайн-статус партнера (події PlayerConnectionChanged немає — див. контракт §3). */
  readonly isPartnerOnline = computed(() => {
    const state = this.roomState();
    if (state === null) return false;
    const partner = this.myRole() === 'Player2' ? state.player1 : state.player2;
    return partner?.isConnected ?? false;
  });

  private readonly connection: HubConnection;

  constructor() {
    this.connection = new HubConnectionBuilder()
      // Тільки відносний шлях — у dev усе йде через проксі /hubs → бекенд.
      .withUrl('/hubs/game')
      .withAutomaticReconnect({
        // Політика завжди повертає число: нескінченні спроби з бекофом до 10 с.
        nextRetryDelayInMilliseconds: ctx => Math.min(1000 * 2 ** ctx.previousRetryCount, 10000),
      })
      .build();

    this.connection.on('StateUpdated', (state: RoomStateDto) => this.applyState(state));
    this.connection.on('ActionFeedback', (fb: ActionFeedbackDto) => this.lastFeedback.set(fb));

    this.connection.onreconnecting(() => this.connectionState.set('reconnecting'));
    this.connection.onreconnected(async () => {
      this.connectionState.set('connected');
      // Групи SignalR втрачаються при розриві — обов'язковий повторний Reconnect.
      const session = this.readSession();
      if (session) await this.reconnectSession(session);
    });
    this.connection.onclose(() => this.connectionState.set('disconnected'));

    // Один інтервал ~500 мс; tick рухається ЛИШЕ коли таймер активний.
    setInterval(() => {
      if (this.anchor().running) this.tick.update(n => n + 1);
    }, 500);
  }

  // ─── Публічні методи ─────────────────────────────────────────────────────────

  /** Старт з'єднання + відновлення сесії з sessionStorage (викликає AppComponent). */
  async tryRestoreSession(): Promise<void> {
    if (!(await this.startConnection())) return;
    const session = this.readSession();
    if (session) await this.reconnectSession(session);
  }

  async createRoom(playerName: string): Promise<void> {
    try {
      const result = await this.connection.invoke<JoinResultDto>('CreateRoom', playerName);
      this.handleJoinResult(result);
    } catch {
      this.errorMessage.set(CONNECTION_ERROR_MESSAGE);
    }
  }

  async joinRoom(roomCode: string, playerName: string): Promise<void> {
    const code = roomCode.trim().toUpperCase(); // нормалізація коду — за контрактом
    try {
      const result = await this.connection.invoke<JoinResultDto>('JoinRoom', code, playerName);
      this.handleJoinResult(result);
    } catch {
      this.errorMessage.set(CONNECTION_ERROR_MESSAGE);
    }
  }

  async performAction(actionType: string, payload: unknown = {}): Promise<ActionFeedbackDto> {
    const session = this.readSession();
    try {
      const result = await this.connection.invoke<ActionFeedbackDto>(
        'PerformAction',
        session?.roomCode,
        session?.playerToken,
        actionType,
        payload,
      );
      this.lastFeedback.set(result);
      return result;
    } catch {
      // Мережева помилка — той самий фідбек, який повертається і кладеться в lastFeedback.
      const offline: ActionFeedbackDto = {
        success: false,
        message: CONNECTION_ERROR_MESSAGE,
        sound: null,
      };
      this.lastFeedback.set(offline);
      return offline;
    }
  }

  /** Вихід у лобі: сесія чищається, сигнали скидаються, з'єднання перезапускається. */
  leaveRoom(): void {
    this.clearSession();
    this.roomState.set(null);
    this.myRole.set('None');
    this.lastFeedback.set(null);
    void this.restartConnection();
  }

  /** Знімає банер помилки лобі (напр. при перемиканні вкладок форми). */
  clearError(): void {
    this.errorMessage.set(null);
  }

  /**
   * Тестовий фідбек для режиму ?debug=true (Етап 3, частина D): кладе
   * тестовий ActionFeedbackDto в lastFeedback, щоб перевірити тост без дій
   * гравця. Успіх/помилка чергуються при кожному виклику. Звук — null
   * (звук реалізує SoundService на Етапі 7).
   */
  setDebugFeedback(): void {
    const success = this.lastFeedback()?.success !== true;
    this.lastFeedback.set({
      success,
      message: success
        ? 'Тестовий тост: приклад успішного фідбеку.'
        : 'Тестовий тост: приклад помилки.',
      sound: null,
    });
  }

  // ─── Приватна логіка ─────────────────────────────────────────────────────────

  /** Повертає true, якщо з'єднання встановлено. */
  private async startConnection(): Promise<boolean> {
    this.connectionState.set('connecting');
    try {
      await this.connection.start();
      this.connectionState.set('connected');
      return true;
    } catch {
      this.connectionState.set('disconnected');
      this.errorMessage.set('Не вдалося підключитися до сервера. Перевірте, чи запущено бекенд.');
      return false;
    }
  }

  private async restartConnection(): Promise<void> {
    try {
      await this.connection.stop();
    } catch {
      // З'єднання вже розірване — stop тут лише для впевненості.
    }
    await this.startConnection();
  }

  /**
   * Reconnect для збереженої сесії: відновлення після F5 (tryRestoreSession)
   * і після розриву зв'язку (onreconnected). Працює для будь-якого статусу.
   */
  private async reconnectSession(session: { roomCode: string; playerToken: string }): Promise<void> {
    try {
      const result = await this.connection.invoke<JoinResultDto>(
        'Reconnect',
        session.roomCode,
        session.playerToken,
      );
      if (result.success) {
        this.myRole.set(result.role);
        if (result.state) this.applyState(result.state);
        this.errorMessage.set(null);
      } else {
        // Сервер сесію не знає — хай користувач входить заново.
        this.clearSession();
        this.roomState.set(null);
        this.myRole.set('None');
        this.errorMessage.set(result.error);
      }
    } catch {
      // З'єднання знову впало під час Reconnect — цикл перепідключення продовжить.
    }
  }

  private handleJoinResult(result: JoinResultDto): void {
    if (!result.success) {
      this.errorMessage.set(result.error);
      return;
    }
    if (result.roomCode && result.playerToken) {
      this.saveSession(result.roomCode, result.playerToken);
    }
    this.myRole.set(result.role);
    if (result.state) this.applyState(result.state);
    this.errorMessage.set(null);
  }

  /** Кожен StateUpdated заново «заякорює» локальний відлік (контракт §7).
   *  Для Won/Lost running=false — використовується заморожене значення з DTO. */
  private applyState(state: RoomStateDto): void {
    this.roomState.set(state);
    this.anchor.set({
      base: state.remainingSeconds,
      at: performance.now(),
      running: state.status === 'InProgress' && state.remainingSeconds > 0,
    });
  }

  private readSession(): { roomCode: string; playerToken: string } | null {
    const roomCode = sessionStorage.getItem(SESSION_ROOM_CODE_KEY);
    const playerToken = sessionStorage.getItem(SESSION_PLAYER_TOKEN_KEY);
    return roomCode && playerToken ? { roomCode, playerToken } : null;
  }

  private saveSession(roomCode: string, playerToken: string): void {
    sessionStorage.setItem(SESSION_ROOM_CODE_KEY, roomCode);
    sessionStorage.setItem(SESSION_PLAYER_TOKEN_KEY, playerToken);
  }

  private clearSession(): void {
    sessionStorage.removeItem(SESSION_ROOM_CODE_KEY);
    sessionStorage.removeItem(SESSION_PLAYER_TOKEN_KEY);
  }
}
