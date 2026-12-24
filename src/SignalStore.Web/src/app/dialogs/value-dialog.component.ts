import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output } from '@angular/core';
import type { JsonValue, SpaceClient, Variable, VariableType } from '@signalstore/client';
import { ValueInputComponent } from '../definitions/value-input.component';
import { DialogFrameComponent } from '../shared/dialog-frame.component';
import { FormRowComponent } from '../shared/form-row.component';
import { Submission } from '../shared/submission';
import { SpacesStore } from '../spaces/spaces-store';
import { draftOf, readDraft } from '../values/value-draft';
import { declaredTypeOf } from '../values/variable-types';

const anyType: VariableType = { kind: 'json' };

@Component({
  selector: 'ss-value-dialog',
  imports: [DialogFrameComponent, FormRowComponent, ValueInputComponent],
  template: `
    <ss-dialog-frame heading="Write value" [subtitle]="variable().path" confirmLabel="Write" [isBusy]="submission.isRunning()" [hasChanges]="draft() !== draftWhenOpened()" [problem]="submission.problem()" (confirm)="write()" (closed)="closed.emit()">
      <ss-form-row label="Value" [problem]="submission.onceAttempted(problem())"><ss-value-input [type]="type()" [(draft)]="draft" /></ss-form-row>
    </ss-dialog-frame>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ValueDialogComponent {
  private readonly space = inject(SpacesStore).selected;

  readonly submission = new Submission();
  readonly variable = input.required<Variable>();
  readonly closed = output<void>();
  readonly type = computed(() => declaredTypeOf(this.variable()) ?? anyType);
  readonly draftWhenOpened = computed(() => draftOf(this.variable().value));
  readonly draft = linkedSignal(() => this.draftWhenOpened());
  private readonly reading = computed(() => readDraft(this.draft(), this.type()));
  readonly problem = computed(() => {
    const reading = this.reading();
    return reading.kind === 'problem' ? reading.problem : undefined;
  });

  write(): void {
    this.submission.attempt();
    const [space, reading, { path }] = [this.space(), this.reading(), this.variable()];
    if (space !== undefined && reading.kind === 'value') this.submission.run(() => writeOrThrow(space, path, reading.value), () => this.closed.emit());
  }
}

async function writeOrThrow(space: SpaceClient, path: string, value: JsonValue): Promise<void> {
  const outcome = await space.writeValue(path, value);
  if (outcome.kind === 'rejected') throw new Error(outcome.reason);
  if (outcome.kind === 'ignoredAsOlder') throw new Error('The variable has a more recent value: nothing was written.');
}
