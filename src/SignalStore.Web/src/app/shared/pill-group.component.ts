import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'ss-pill-group',
  template: `
    <ng-content select="[pillGroupName]"><span class="name">{{ label() }}</span></ng-content>
    <div class="pills"><ng-content /></div>
  `,
  styles: `
    :host { display: grid; grid-template-columns: 84px 1fr; align-items: start; gap: 8px; padding: 5px 12px; }
    .name { height: 24px; color: var(--text-secondary); font-size: 0.75rem; font-weight: 500; line-height: 24px; }
    .pills { display: flex; flex-wrap: wrap; gap: 4px; }
  `,
  host: { role: 'group', '[attr.aria-label]': 'label()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PillGroupComponent {
  readonly label = input.required<string>();
}
