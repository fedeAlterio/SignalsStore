import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import type { Variable } from '@signalstore/client';
import { CodeEditorComponent } from '../code-editor/code-editor.component';
import { DialogFrameComponent } from '../shared/dialog-frame.component';
import { draftOf } from '../values/value-draft';
import { textOfInstant } from '../values/value-text';
import { unitOf } from '../values/variable-types';

const fewestLines = 4;
const mostLines = 24;

@Component({
  selector: 'ss-whole-value-dialog',
  imports: [CodeEditorComponent, DialogFrameComponent],
  template: `
    <ss-dialog-frame heading="Value" [subtitle]="variable().path" [width]="640" [isOnlyToRead]="true" (closed)="closed.emit()">
      @if (variable().error; as error) {
        <p class="whole-text problem" role="alert">{{ error }}</p>
      } @else if (isJson()) {
        <ss-code-editor name="Value" language="json" [isReadOnly]="true" [lines]="lines()" [code]="text()" />
      } @else {
        <p class="whole-text">{{ text() }}</p>
        @if (unit(); as unit) {
          <p class="note">{{ unit }}</p>
        }
      }
      <p class="note">Changed {{ changedAt() }}</p>
      @if (variable().definition.kind === 'plain') {
        <button dialogFooter type="button" class="button" (click)="write.emit()">Write value</button>
      }
    </ss-dialog-frame>
  `,
  styles: `
    .whole-text { margin: 0; font-family: var(--font-mono); font-size: 0.8125rem; white-space: pre-wrap; overflow-wrap: anywhere; user-select: text; }
    .note { margin: 8px 0 0; color: var(--text-faint); font-size: 0.75rem; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WholeValueDialogComponent {
  readonly variable = input.required<Variable>();
  readonly write = output<void>();
  readonly closed = output<void>();
  readonly text = computed(() => draftOf(this.variable().value));
  readonly isJson = computed(() => typeof this.variable().value === 'object' && this.variable().value !== null);
  readonly lines = computed(() => Math.min(Math.max(this.text().split('\n').length, fewestLines), mostLines));
  readonly unit = computed(() => unitOf(this.variable()));
  readonly changedAt = computed(() => textOfInstant(this.variable().valueChangedAt));
}
