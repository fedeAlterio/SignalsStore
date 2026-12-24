import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { FoundNamespace } from '@signalstore/client';
import { IconComponent } from '../shared/icon.component';
import { OwnGrainBadgeComponent } from '../table/own-grain-badge.component';

@Component({
  selector: 'ss-found-namespace-row',
  imports: [IconComponent, OwnGrainBadgeComponent],
  template: `
    <div role="cell" class="cell cell--name cell--name-of-namespace">
      <button type="button" class="toggle" [title]="'Show ' + namespace().path + ' in the tree'" (click)="opened.emit()">
        <ss-icon class="kind" name="namespace" />
        <span class="name">{{ namespace().path }}</span>
        @if (namespace().runsOnItsOwnGrain) {
          <ss-own-grain-badge />
        }
      </button>
    </div>
    <div role="cell" class="cell cell--description cell--description-of-namespace" [title]="namespace().description">{{ namespace().description }}</div>
  `,
  styleUrls: ['../table/row.scss', '../table/table-row.scss'],
  host: { role: 'row' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FoundNamespaceRowComponent {
  readonly namespace = input.required<FoundNamespace>();
  readonly opened = output<void>();
}
