import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { IconComponent } from '../shared/icon.component';
import { MenuItemComponent } from '../shared/menu-item.component';
import { MenuComponent } from '../shared/menu.component';
import { VariableActions } from '../table/variable-actions';

@Component({
  selector: 'ss-space-options-menu',
  imports: [IconComponent, MenuComponent, MenuItemComponent],
  template: `
    <ss-menu buttonClass="icon-button" name="Options of the space">
      <ss-icon menuLabel name="more" />
      <button ssMenuItem (click)="actions.chooseHowValuesAreSaved()">Saving of the values</button>
      <button ssMenuItem kind="dangerousAction" (click)="actions.deleteTheSpace()">Delete this space</button>
    </ss-menu>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SpaceOptionsMenuComponent {
  readonly actions = inject(VariableActions);
}
