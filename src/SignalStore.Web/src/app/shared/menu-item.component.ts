import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { IconComponent } from './icon.component';

export type MenuItemKind = 'action' | 'dangerousAction' | 'oneOfMany';

const roles: Readonly<Record<MenuItemKind, string>> = { action: 'menuitem', dangerousAction: 'menuitem', oneOfMany: 'menuitemradio' };

@Component({
  selector: 'button[ssMenuItem]',
  imports: [IconComponent],
  template: `
    @if (canBeChecked()) {
      <ss-icon name="check" [size]="13" [style.visibility]="isChecked() ? 'visible' : 'hidden'" />
    }
    <ng-content />
  `,
  styles: ':host(.dangerous) { color: var(--danger); }',
  host: { type: 'button', class: 'popup__item', '[class.dangerous]': "kind() === 'dangerousAction'", '[attr.role]': 'role()', '[attr.aria-checked]': 'canBeChecked() ? isChecked() : null' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MenuItemComponent {
  readonly kind = input<MenuItemKind>('action');
  readonly isChecked = input(false);
  readonly role = computed(() => roles[this.kind()]);
  readonly canBeChecked = computed(() => this.kind() === 'oneOfMany');
}
