import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import type { Namespace } from '@signalstore/client';
import { IconComponent } from '../shared/icon.component';
import { MenuItemComponent } from '../shared/menu-item.component';
import { MenuComponent } from '../shared/menu.component';
import { indentationOf } from './indentation';
import { OwnGrainBadgeComponent } from './own-grain-badge.component';
import { VariableActions } from './variable-actions';

@Component({
  selector: 'ss-namespace-row',
  imports: [IconComponent, MenuComponent, MenuItemComponent, OwnGrainBadgeComponent],
  template: `
    <div role="cell" class="cell cell--name cell--name-of-namespace" [style.padding-left.px]="indentationOf(depth())">
      <button type="button" class="toggle" [title]="namespace().path" [attr.aria-expanded]="isExpanded()" (click)="toggled.emit()">
        <ss-icon [name]="isExpanded() ? 'chevronDown' : 'chevronRight'" [size]="13" />
        <ss-icon class="kind" name="namespace" />
        <span class="name">{{ name() }}</span>
        @if (namespace().grain !== 'ofTheNamespaceAbove') {
          <ss-own-grain-badge />
        }
      </button>
    </div>
    <div role="cell" class="cell cell--description cell--description-of-namespace" [title]="namespace().description">{{ namespace().description }}</div>
    <div role="cell" class="cell cell--actions">
      <button type="button" class="icon-button" title="Add a variable here" [attr.aria-label]="'Add a variable in ' + namespace().path" (click)="actions.addAVariable(namespace().path)"><ss-icon name="add" /></button>
      <ss-menu buttonClass="icon-button" [name]="'More for ' + namespace().path">
        <ss-icon menuLabel name="more" />
        <button ssMenuItem (click)="actions.addANamespace(namespace().path)">New namespace here</button>
        <button ssMenuItem (click)="actions.describe(namespace())">Edit description</button>
        <button ssMenuItem (click)="actions.chooseHowValuesAreSaved(namespace().path)">Saving of the values</button>
        @if (namespace().grain === 'itsOwn') {
          <button ssMenuItem (click)="actions.bringBackToItsParentGrain(namespace().path)">Run with the namespace above</button>
        } @else if (namespace().grain === 'ofTheNamespaceAbove') {
          <button ssMenuItem (click)="actions.moveToItsOwnGrain(namespace().path)">Run on its own grain</button>
        }
        <button ssMenuItem kind="dangerousAction" (click)="actions.deleteTheNamespace(namespace().path)">Delete</button>
      </ss-menu>
    </div>
  `,
  styleUrls: ['./row.scss', './table-row.scss'],
  host: { role: 'row' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NamespaceRowComponent {
  readonly actions = inject(VariableActions);
  readonly indentationOf = indentationOf;
  readonly namespace = input.required<Namespace>();
  readonly depth = input.required<number>();
  readonly isExpanded = input.required<boolean>();
  readonly toggled = output<void>();
  readonly name = computed(() => this.namespace().path.split('.').at(-1) ?? '');
}
