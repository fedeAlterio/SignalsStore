import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import type { Space } from '@signalstore/client';
import { placeInTheSpace } from '../navigation/place';
import { PlaceLinkDirective } from '../navigation/place-link.directive';
import { IconComponent } from '../shared/icon.component';

@Component({
  selector: 'ss-space-card',
  imports: [DatePipe, IconComponent, PlaceLinkDirective],
  template: `
    <a [ssPlaceLink]="place()">
      <ss-icon name="spaces" [size]="18" />
      <span class="texts">
        <span class="name" [title]="space().name">{{ space().name }}</span>
        <span class="muted created">Created {{ space().createdAt | date: 'd MMM y' }}</span>
      </span>
    </a>
  `,
  styles: `
    :host { min-width: 0; }
    a { display: flex; align-items: center; gap: 14px; padding: 16px; border: 1px solid var(--border); background: var(--bg-elevated); color: var(--text); text-decoration: none; }
    a:hover { border-color: var(--border-control); background: var(--bg-hover); }
    ss-icon { color: var(--accent); }
    .texts { display: flex; flex-direction: column; gap: 4px; min-width: 0; }
    .name { overflow: hidden; font-weight: 500; text-overflow: ellipsis; white-space: nowrap; }
    .created { font-size: 0.75rem; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SpaceCardComponent {
  readonly space = input.required<Space>();
  readonly place = computed(() => placeInTheSpace(this.space().name));
}
