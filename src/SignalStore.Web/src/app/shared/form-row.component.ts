import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'ss-form-row',
  template: `
    <span class="label">{{ label() }}</span>
    <div class="control">
      <ng-content />
      @if (hint(); as hint) {
        <p class="hint">{{ hint }}</p>
      }
      @if (problem(); as problem) {
        <p class="problem" role="alert">{{ problem }}</p>
      }
    </div>
  `,
  styles: `
    :host { display: grid; grid-template-columns: 112px minmax(0, 1fr); column-gap: 12px; }
    .label { padding-top: 7px; color: var(--text-secondary); font-size: 0.8125rem; }
    .control { display: flex; flex-direction: column; gap: 6px; min-width: 0; }
    .hint { margin: 0; color: var(--text-faint); font-size: 0.75rem; }
    .problem { font-size: 0.75rem; }
    @media (max-width: 560px) { :host { grid-template-columns: minmax(0, 1fr); row-gap: 4px; } .label { padding-top: 0; } }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FormRowComponent {
  readonly label = input.required<string>();
  readonly hint = input<string>();
  readonly problem = input<string>();
}
