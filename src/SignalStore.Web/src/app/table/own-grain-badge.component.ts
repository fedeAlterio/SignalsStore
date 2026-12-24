import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'ss-own-grain-badge',
  template: `<span title="This namespace runs on its own grain: its variables and scripts scale apart from the namespace above.">own grain</span>`,
  styles: `
    :host { flex: none; padding: 1px 6px; border: 1px solid var(--border-control); color: var(--accent); font-size: 0.6875rem; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OwnGrainBadgeComponent {}
