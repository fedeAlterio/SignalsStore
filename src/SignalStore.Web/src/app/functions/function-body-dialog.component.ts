import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output } from '@angular/core';
import type { SpaceFunction } from '@signalstore/client';
import { CodeEditorComponent } from '../code-editor/code-editor.component';
import { problemsInARejection } from '../code-editor/problems-in-a-rejection';
import { DialogFrameComponent } from '../shared/dialog-frame.component';
import { Submission } from '../shared/submission';
import { FunctionsStore } from './functions-store';

@Component({
  selector: 'ss-function-body-dialog',
  imports: [CodeEditorComponent, DialogFrameComponent],
  template: `
    <ss-dialog-frame heading="Function body" [subtitle]="edited().name" [width]="820" [isBusy]="submission.isRunning()" [hasChanges]="body() !== edited().definition.body" (confirm)="save()" (closed)="closed.emit()">
      <p class="muted">Everything that uses this function runs the new body.</p>
      <ss-code-editor name="Body" [lines]="18" [problems]="problems()" [(code)]="body" />
    </ss-dialog-frame>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FunctionBodyDialogComponent {
  private readonly functions = inject(FunctionsStore);

  readonly submission = new Submission();
  readonly edited = input.required<SpaceFunction>();
  readonly closed = output<void>();
  readonly body = linkedSignal(() => this.edited().definition.body);
  readonly problems = computed(() => problemsInARejection(this.submission.problem() ?? ''));

  save(): void {
    this.submission.run(() => this.functions.saveTheBody(this.edited(), this.body()), () => this.closed.emit());
  }
}
