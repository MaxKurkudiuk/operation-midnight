import { Injectable, signal } from '@angular/core';
import { ActionFeedbackDto } from '../models/game.models';

/** Ключ стану Mute в localStorage (канон 7.3; переживає перезавантаження). */
const MUTE_STORAGE_KEY = 'om.muted';

/** Безпечне читання localStorage (приватний режим може кидати). */
function readStoredMute(): boolean {
  try {
    return localStorage.getItem(MUTE_STORAGE_KEY) === 'true';
  } catch {
    return false;
  }
}

/**
 * Звуковий сервіс (крок 7.3 Етапу 7): синтез через Web Audio API
 * (OscillatorNode + GainNode з плавною огинаючою) — жодних .mp3 і
 * зовнішніх бібліотек. П'ять типів ефектів: click/success/error/launch/
 * victory (канон 7.3). Фідбек-звук — ЛИШЕ за полем feedback.sound
 * (контракт §4/§7; null — тиша). Локальні кліки — делегований обробник
 * на document (capture): button/[role="button"]/a/input[type="checkbox"]
 * → playClick(); так покриваються всі кнопки (модалки, HUD, лобі) без
 * правки кожного компонента.
 */
@Injectable({ providedIn: 'root' })
export class SoundService {
  /** Мьют: початкове значення з localStorage; toggleMute() зберігає новий стан. */
  readonly muted = signal<boolean>(readStoredMute());

  /** AudioContext створюється ЛЕНИВО — лише після першого жесту/звуку. */
  private ctx: AudioContext | null = null;

  constructor() {
    // Autoplay-політика: перший жест користувача розблоковує контекст
    // (resume) — обробники знімаються після першого спрацювання.
    const unlock = (): void => {
      void this.context()?.resume();
      document.removeEventListener('pointerdown', unlock);
      document.removeEventListener('keydown', unlock);
    };
    document.addEventListener('pointerdown', unlock);
    document.addEventListener('keydown', unlock);

    // Делеговані локальні кліки (capture-фаза — до обробників компонентів).
    document.addEventListener('click', this.onDelegatedClick, true);
  }

  // ─── Публічні методи ─────────────────────────────────────────────────────────

  /** Перемикає мьют і зберігає стан у localStorage. */
  toggleMute(): void {
    const next = !this.muted();
    this.muted.set(next);
    try {
      localStorage.setItem(MUTE_STORAGE_KEY, String(next));
    } catch {
      // localStorage недоступний — стан лишається лише в пам'яті.
    }
  }

  /** Короткий м'який клік (локальні дії, кнопки). */
  playClick(): void {
    if (this.muted()) return;
    this.tone({ freq: 660, startIn: 0, duration: 0.05, type: 'sine', peak: 0.06 });
  }

  /** Двотоновий дзвіночок (успіх дії). */
  playSuccess(): void {
    if (this.muted()) return;
    this.tone({ freq: 880, startIn: 0, duration: 0.14, type: 'sine', peak: 0.1 });
    this.tone({ freq: 1318.5, startIn: 0.12, duration: 0.22, type: 'sine', peak: 0.1 });
  }

  /** Низький глухий сигнал (помилка дії). */
  playError(): void {
    if (this.muted()) return;
    this.tone({ freq: 160, endFreq: 110, startIn: 0, duration: 0.28, type: 'triangle', peak: 0.12 });
  }

  /** Короткий «пусковий» тон із підйомом частоти (натискання ПУСК). */
  playLaunch(): void {
    if (this.muted()) return;
    this.tone({ freq: 320, endFreq: 880, startIn: 0, duration: 0.3, type: 'sawtooth', peak: 0.07 });
  }

  /** Святковий акорд C-E-G-C (перемога). */
  playVictory(): void {
    if (this.muted()) return;
    const chord = [523.25, 659.25, 783.99, 1046.5];
    chord.forEach((freq, i) => {
      this.tone({ freq, startIn: i * 0.09, duration: 0.7 - i * 0.08, type: 'sine', peak: 0.09 });
    });
  }

  /**
   * Фідбек-звук за контрактом §4/§7: sound → відповідний метод;
   * sound === null → НІЧОГО не грати. Жодних інших правил немає.
   */
  playForFeedback(feedback: ActionFeedbackDto | null): void {
    switch (feedback?.sound) {
      case 'click':
        this.playClick();
        break;
      case 'success':
        this.playSuccess();
        break;
      case 'error':
        this.playError();
        break;
      case 'launch':
        this.playLaunch();
        break;
      case 'victory':
        this.playVictory();
        break;
      default:
        // null/undefined — тиша (наприклад, гейти ПУСК або Lost).
        break;
    }
  }

  // ─── Приватна логіка ─────────────────────────────────────────────────────────

  /** Делегований клік: кнопки/посилання/чекбокси → м'який клік. */
  private readonly onDelegatedClick = (event: MouseEvent): void => {
    if (this.muted()) return;
    const target = event.target;
    if (!(target instanceof Element)) return;
    if (target.closest('button, [role="button"], a, input[type="checkbox"]')) {
      this.playClick();
    }
  };

  /** Лениве створення AudioContext (за першим жестом або першим звуком). */
  private context(): AudioContext | null {
    if (this.ctx === null) {
      const Ctor: typeof AudioContext | undefined =
        window.AudioContext ??
        (window as Window & { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
      if (Ctor === undefined) return null;
      this.ctx = new Ctor();
    }
    return this.ctx;
  }

  /** Один осцилятор з плавною огинаючою (attack 10 мс → експоненційний спад). */
  private tone(opts: {
    freq: number;
    endFreq?: number;
    startIn: number;
    duration: number;
    type: OscillatorType;
    peak: number;
  }): void {
    const ctx = this.context();
    if (ctx === null) return;
    // Контекст може бути ще suspended (resume асинхронний): запускаємо resume,
    // а планований тон відіграє коректно після переходу в running (currentTime
    // під час suspend заморожується).
    if (ctx.state === 'suspended') void ctx.resume();
    const t0 = ctx.currentTime + opts.startIn;
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    osc.type = opts.type;
    osc.frequency.setValueAtTime(opts.freq, t0);
    if (opts.endFreq !== undefined) {
      osc.frequency.linearRampToValueAtTime(opts.endFreq, t0 + opts.duration);
    }
    gain.gain.setValueAtTime(0, t0);
    gain.gain.linearRampToValueAtTime(opts.peak, t0 + 0.01);
    gain.gain.exponentialRampToValueAtTime(0.0001, t0 + opts.duration);
    osc.connect(gain);
    gain.connect(ctx.destination);
    osc.start(t0);
    osc.stop(t0 + opts.duration + 0.05);
  }
}
