import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ACTIONS } from '../../../../../core/models/action-types';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/**
 * Модалка «Щиток генератора» (Гравець 2, Етап 6D): 4 тумблери-кнопки
 * «УВІМК»/«ВИМК» — стан room3.generatorSwitches[index], клік по кожному →
 * R3_TOGGLE_SWITCH { index }. Нумерація 1..4 — як тост сервера («Тумблер
 * N перемкнуто.», контракт §5); жодних додаткових шкал (канон 6.3.2 —
 * результат P2 бачить на радарі, а P1 — на панелі приладів). Фідбек —
 * через тост (тексти сервера). Дані — лише з hub.roomState(); фокус-пастка —
 * у PuzzleModalWrapper.
 */
@Component({
  selector: 'app-generator-modal',
  templateUrl: './generator-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GeneratorModalComponent {
  protected readonly hub = inject(GameHubService);

  private readonly room3 = computed(() => this.hub.roomState()?.room3 ?? null);

  /** Поточні стани тумблерів (room3.generatorSwitches; [] — немає стану).
   *  Кількість кнопок — зі стану, без захардкодженої четвірки. */
  protected readonly switches = computed<boolean[]>(() => this.room3()?.generatorSwitches ?? []);

  /** aria-label «Тумблер N — УВІМК/ВИМК» (N = index + 1 — як тост сервера). */
  protected ariaLabel(index: number, on: boolean): string {
    return `Тумблер ${index + 1} — ${on ? 'УВІМК' : 'ВИМК'}`;
  }

  /** R3_TOGGLE_SWITCH { index }; фідбек («Тумблер N перемкнуто.» /
   *  «Живлення в нормі! На радарі з'явився маршрут.») — через тост. */
  protected toggle(index: number): void {
    void this.hub.performAction(ACTIONS.R3_TOGGLE_SWITCH, { index });
  }
}
