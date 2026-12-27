import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core';
import { ACTIONS } from '../../../../../core/models/action-types';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/**
 * Шкали та зелені зони індикаторів (контракт §5: 70..80 °C / 220..240 V).
 * Максимуми шкал покривають УСІ досяжні значення: максимальна температура —
 * 95 °C (тумблери 1+2+3: 20+35+25+15), максимальна напруга — 260 V (усі 4
 * тумблери). Межі зон — калібрування відображення: стан передає лише
 * прапорець isPowerBalanced, самі межі сервер не надсилає.
 */
const TEMP_SCALE_MAX = 100;
const TEMP_ZONE_MIN = 70;
const TEMP_ZONE_MAX = 80;
const VOLT_SCALE_MAX = 260;
const VOLT_ZONE_MIN = 220;
const VOLT_ZONE_MAX = 240;

/** Положення зони на шкалі у відсотках (ліворуч + ширина). */
function zonePercent(min: number, max: number, scaleMax: number): { left: number; width: number } {
  return { left: (min / scaleMax) * 100, width: ((max - min) / scaleMax) * 100 };
}

/** Позиція мітки значення на шкалі у відсотках (кламп 0..100). */
function markerPercent(value: number, scaleMax: number): number {
  return Math.min(100, Math.max(0, (value / scaleMax) * 100));
}

/**
 * Модалка «Панель приладів і навігатор» (Гравець 1, Етап 6C): два індикатори
 * живлення — engineTemp (шкала 0..100 °C, зелена зона 70..80) і engineVoltage
 * (шкала 0..260 V, зелена зона 220..240) — ОНОВЛЮЮТЬСЯ В РЕАЛЬНОМУ ЧАСІ зі
 * стану (P2 перемикає тумблери → StateUpdated → computed); блок навігатора:
 * поле коду (нормалізація — ТІЛЬКИ на сервері) + кнопка «Прокласти маршрут»
 * → R3_SET_COORDINATES { code }. Гейт (контракт §5): при !isPowerBalanced —
 * поле й кнопка ВИМКНЕНІ + підказка «Навігатор не реагує: немає живлення.»;
 * при isCoordinatesSolved — замість форми стан «Маршрут: NP-90-24». Код
 * диктує P2 з радара — дашборд не є джерелом коду для зчитування. Дані —
 * лише з hub.roomState(); дії — лише через ACTIONS; фокус-пастка — у
 * PuzzleModalWrapper.
 */
@Component({
  selector: 'app-sleigh-dashboard-modal',
  templateUrl: './sleigh-dashboard-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SleighDashboardModalComponent {
  protected readonly hub = inject(GameHubService);

  private readonly room3 = computed(() => this.hub.roomState()?.room3 ?? null);

  /** Температура двигуна (°C) — реальний час зі стану room3. */
  protected readonly engineTemp = computed(() => this.room3()?.engineTemp ?? 0);

  /** Напруга двигуна (V) — реальний час зі стану room3. */
  protected readonly engineVoltage = computed(() => this.room3()?.engineVoltage ?? 0);

  /** Живлення в нормі: гейт навігатора (контракт §5, R3_SET_COORDINATES). */
  protected readonly isPowerBalanced = computed(() => this.room3()?.isPowerBalanced ?? false);

  /** Маршрут прокладено: замість форми — стан «Маршрут: NP-90-24». */
  protected readonly isCoordinatesSolved = computed(() => this.room3()?.isCoordinatesSolved ?? false);

  // Статичні позиції зон на шкалах (константи вище — калібрування відображення).
  protected readonly tempZone = zonePercent(TEMP_ZONE_MIN, TEMP_ZONE_MAX, TEMP_SCALE_MAX);
  protected readonly voltZone = zonePercent(VOLT_ZONE_MIN, VOLT_ZONE_MAX, VOLT_SCALE_MAX);

  /** Максимуми шкал — для підписів «0 … max» під шкалою. */
  protected readonly tempScaleMax = TEMP_SCALE_MAX;
  protected readonly voltScaleMax = VOLT_SCALE_MAX;

  /** Позиції міток поточних значень на шкалах (%). */
  protected readonly tempMarker = computed(() => markerPercent(this.engineTemp(), TEMP_SCALE_MAX));
  protected readonly voltMarker = computed(() => markerPercent(this.engineVoltage(), VOLT_SCALE_MAX));

  /** Введений P1 код (локальний стан форми; на сервер не надсилається,
   *  доки не натиснено «Прокласти маршрут»). */
  protected readonly code = signal('');

  protected onCodeInput(event: Event): void {
    this.code.set((event.target as HTMLInputElement | null)?.value ?? '');
  }

  /** R3_SET_COORDINATES { code }; фідбек сервера (у т.ч. «Введіть код
   *  маршруту.» для порожнього) — через тост; валідацію НЕ дублюємо
   *  (патерн garage-door-modal К2). */
  protected submit(): void {
    void this.hub.performAction(ACTIONS.R3_SET_COORDINATES, { code: this.code() });
  }
}
