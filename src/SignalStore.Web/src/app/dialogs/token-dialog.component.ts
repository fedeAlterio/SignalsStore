import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DialogFrameComponent } from '../shared/dialog-frame.component';
import { FormRowComponent } from '../shared/form-row.component';
import { Submission } from '../shared/submission';
import { TextInputComponent } from '../shared/text-input.component';
import { SignalStoreConnection } from '../signal-store/signal-store-connection';

@Component({
  selector: 'ss-token-dialog',
  imports: [DialogFrameComponent, FormRowComponent, TextInputComponent],
  template: `
    <ss-dialog-frame heading="Access token" [width]="440" confirmLabel="Continue" (confirm)="use()" (closed)="connection.needsAnotherToken.set(false)">
      <ss-form-row label="Token" hint="This server asks for its access token. It is kept until this tab is closed." [problem]="submission.onceAttempted(problem())">
        <ss-text-input type="password" [(text)]="token" />
      </ss-form-row>
    </ss-dialog-frame>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TokenDialogComponent {
  readonly connection = inject(SignalStoreConnection);
  readonly token = signal('');
  readonly submission = new Submission();
  readonly problem = computed(() => (this.token().trim() === '' ? 'Write the token.' : undefined));

  use(): void {
    this.submission.attempt();
    if (this.problem() === undefined) this.connection.useTheToken(this.token().trim());
  }
}
