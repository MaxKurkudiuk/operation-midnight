import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, output, signal } from '@angular/core';
import { Hotspot, RoomSceneConfig } from '../../../../core/models/hotspot.models';
import { GameHubService } from '../../../../core/services/game-hub.service';
import { getScene } from '../../config/rooms.config';

/**
 * Компонент 2D-сцени (крок 3.3 Етапу 3): адаптивний контейнер 16:9, фон,
 * %-хотспоти з rooms.config залежно від кімнати/ролі, мапа «вирішено» з
 * RoomStateDto, режим калібрування ?debug=true. Клік по хотспоту лише емітить
 * (selectHotspot) — модалки відкриває GameContainerComponent (Етапи 4–5);
 * жодних дій (ACTIONS) і звуку.
 */
@Component({
  selector: 'app-room-stage',
  templateUrl: './room-stage.component.html',
  styleUrl: './room-stage.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RoomStageComponent {
  protected readonly hub = inject(GameHubService);
  private readonly document = inject(DOCUMENT);

  /** Клік по хотспоту: еміт зони; модалки відкриває GameContainerComponent. */
  readonly selectHotspot = output<Hotspot>();

  /** Режим калібрування ?debug=true: рамка berry + id і координати всіх зон. */
  protected readonly isDebug: boolean;

  /** Типова підказка в рядку підписів, коли жодна зона не під курсором/фокусом. */
  protected readonly defaultHint = 'Наведіть на зону сцени, щоб побачити її назву';

  /** Підпис зони під курсором/фокусом — фіксований рядок ПІД сценою. */
  protected readonly activeLabel = signal<string | null>(null);

  constructor() {
    // ?debug=true читаємо через DOCUMENT (location.search), як лобі читає ?room=.
    const view = this.document.defaultView;
    this.isDebug = view !== null && new URLSearchParams(view.location.search).get('debug') === 'true';
  }

  // ─── Сцена та хотспоти ────────────────────────────────────────────────────────

  /** Поточна сцена з rooms.config за currentRoomIndex + myRole(). */
  private readonly scene = computed<RoomSceneConfig | null>(() => {
    const state = this.hub.roomState();
    const role = this.hub.myRole();
    if (state === null || role === 'None') return null;
    return getScene(state.currentRoomIndex, role);
  });

  /** Фон на весь контейнер (рівно 16:9 — object-cover нічого не обрізає). */
  protected readonly background = computed(() => this.scene()?.background ?? null);

  /** Хотспоти поточної сцени (координати строго в межах 0..100, без перекриттів). */
  protected readonly hotspots = computed<Hotspot[]>(() => this.scene()?.hotspots ?? []);

  // ─── Мапа «вирішено» (RoomStateDto) ───────────────────────────────────────────

  /**
   * Мапа «hotspot.id → boolean» з RoomStateDto. Кімната 1 (4C–4D), Кімната 2
   * (5C–5D) і Кімната 3 (6C–6D) — усі підтверджені реальними прапорцями стану.
   */
  private readonly solvedMap = computed<Record<string, boolean>>(() => {
    const state = this.hub.roomState();
    if (state === null) return {};
    const solved: Record<string, boolean> = {
      // Кімната 1: вітальня / комора ельфів
      'room1-p1-garland': state.room1.isGarlandSolved,
      'room1-p1-drawer': state.room1.isDrawerOpen,
      'room1-p1-clock': state.room1.isClockSolved,
      'room1-p2-radio': state.room1.isRadioSolved,
      'room1-p2-elf-board': false,
      // Кімната 2: пакувальний пульт / архів листів (прапорці підтверджені 5D)
      'room2-p1-conveyor': state.room2.packedGiftsCount === 3,
      'room2-p1-pneumatic-send': state.room2.isPackageSent,
      // Двері гаража «вирішені», коли гру перенесено в кімнату 3.
      'room2-p1-garage-door': state.currentRoomIndex === 3,
      // Каталог листів — довідник, а не загадка (завжди false).
      'room2-p2-letter-archive': false,
      'room2-p2-pneumatic-receive': state.room2.isPackageOpened,
      // Кімната 3: кабіна санчат / метеостанція (прапорці підтверджені 6D):
      // dashboard ← isCoordinatesSolved; power-generator ← isPowerBalanced;
      // weather-radar — довідковий екран (завжди false); launch — кнопка, а
      // не загадка (false; на Won/Lost сцену все одно накриває екран
      // завершення).
      'room3-p1-sleigh-dashboard': state.room3.isCoordinatesSolved,
      'room3-p1-launch': false,
      'room3-p2-power-generator': state.room3.isPowerBalanced,
      'room3-p2-weather-radar': false,
      'room3-p2-launch': false,
    };
    return solved;
  });

  /** Чи вирішена зона (маленька pine-галочка в куті). */
  protected isSolved(spotId: string): boolean {
    return this.solvedMap()[spotId] ?? false;
  }

  // ─── Рядок підписів під сценою ────────────────────────────────────────────────

  /** Ставить/знімає підпис зони під курсором або у фокусі. */
  protected setActiveLabel(label: string | null): void {
    this.activeLabel.set(label);
  }
}
