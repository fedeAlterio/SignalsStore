import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormRowComponent } from './form-row.component';

@Component({
  selector: 'ss-paths-used-by-a-script',
  imports: [FormRowComponent],
  template: `
    @if (reads().length > 0) {
      <ss-form-row label="Reads"><span class="paths">{{ reads().join(', ') }}</span></ss-form-row>
    }
    @if (writes().length > 0) {
      <ss-form-row label="Writes"><span class="paths">{{ writes().join(', ') }}</span></ss-form-row>
    }
  `,
  styles: `
    :host([hidden]) { display: none; }
    .paths { padding-top: 7px; color: var(--text-secondary); font-family: var(--font-mono); font-size: 0.75rem; overflow-wrap: anywhere; }
    @media (max-width: 560px) { .paths { padding-top: 0; } }
  `,
  host: { class: 'fields', '[hidden]': 'reads().length + writes().length === 0' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PathsUsedByAScriptComponent {
  readonly reads = input.required<readonly string[]>();
  readonly writes = input.required<readonly string[]>();
}
