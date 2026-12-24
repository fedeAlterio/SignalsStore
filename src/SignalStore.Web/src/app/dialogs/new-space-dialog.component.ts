import { ChangeDetectionStrategy, Component, computed, inject, output, signal } from '@angular/core';
import { DialogFrameComponent } from '../shared/dialog-frame.component';
import { FormRowComponent } from '../shared/form-row.component';
import { Submission } from '../shared/submission';
import { TextInputComponent } from '../shared/text-input.component';
import { SignalStoreConnection } from '../signal-store/signal-store-connection';

@Component({
  selector: 'ss-new-space-dialog',
  imports: [DialogFrameComponent, FormRowComponent, TextInputComponent],
  template: `
    <ss-dialog-frame heading="New space" confirmLabel="Create" [isBusy]="submission.isRunning()" [problem]="submission.problem()" (confirm)="create()" (closed)="closed.emit()">
      <ss-form-row label="Name" hint="Spaces are isolated from each other: each one has its own variables." [problem]="submission.onceAttempted(nameProblem())">
        <ss-text-input [(text)]="name" />
      </ss-form-row>
    </ss-dialog-frame>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NewSpaceDialogComponent {
  private readonly connection = inject(SignalStoreConnection);

  readonly submission = new Submission();
  readonly created = output<string>();
  readonly closed = output<void>();
  readonly name = signal('');
  readonly nameProblem = computed(() => (this.name().trim() === '' ? 'Write a name.' : undefined));

  create(): void {
    this.submission.attempt();
    if (this.nameProblem() === undefined) this.submission.run(() => this.connection.client().createSpace(this.name().trim()), ({ name }) => this.created.emit(name));
  }
}
