import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { DialogFrameComponent } from '../shared/dialog-frame.component';
import { Submission } from '../shared/submission';
import type { Confirmation } from './open-dialog';

@Component({
  selector: 'ss-confirmation-dialog',
  imports: [DialogFrameComponent],
  template: `
    <ss-dialog-frame [heading]="confirmation().heading" [width]="440" [confirmLabel]="confirmation().confirmLabel" [isDangerous]="true" [isBusy]="submission.isRunning()" [problem]="submission.problem()" (confirm)="submission.run(confirmation().work, close)" (closed)="closed.emit()">
      <p class="question">{{ confirmation().question }}</p>
    </ss-dialog-frame>
  `,
  styles: '.question { margin: 0; line-height: 1.5; overflow-wrap: anywhere; }',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConfirmationDialogComponent {
  readonly submission = new Submission();
  readonly confirmation = input.required<Confirmation>();
  readonly closed = output<void>();
  readonly close = () => this.closed.emit();
}
