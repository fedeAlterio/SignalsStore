import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'button[ssPill]',
  template: '<ng-content />',
  styles: `
    :host { height: 24px; padding: 0 8px; border: 1px solid var(--border); background: none; color: var(--text-secondary); font-size: 0.75rem; white-space: nowrap; }
    :host(:hover) { border-color: var(--border-control); color: var(--text); }
    :host([aria-pressed='true']) { border-color: transparent; background: color-mix(in srgb, var(--pill-color) 18%, transparent); color: var(--pill-color); }
    @media (pointer: coarse) { :host { height: 32px; } }
  `,
  host: { type: 'button', '[attr.aria-pressed]': 'isOn()', '[style.--pill-color]': 'color()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PillComponent {
  readonly isOn = input.required<boolean>();
  readonly color = input('var(--text)');
}
