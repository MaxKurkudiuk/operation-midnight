import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { GameHubService } from '../../../../../core/services/game-hub.service';

/**
 * Модалка «Шухляда каміна» (Гравець 1, Етап 4C): лише відображення стану —
 * жодних дій гравця. !isDrawerOpen → «Шухляда заблокована магічним замком
 * від ялинки»; відкрита → картка-записка з частотою «104.5 FM» (значення
 * — константа контракту §6, не дублює стан). Дані — лише з hub.roomState().
 */
@Component({
  selector: 'app-drawer-modal',
  templateUrl: './drawer-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DrawerModalComponent {
  protected readonly hub = inject(GameHubService);

  /** Шухляда відчинена (сервер ставить разом з isGarlandSolved). */
  protected readonly isOpen = computed(() => this.hub.roomState()?.room1.isDrawerOpen ?? false);
}
