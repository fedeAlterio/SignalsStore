import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output } from '@angular/core';
import { DialogFrameComponent } from '../shared/dialog-frame.component';
import { FormRowComponent } from '../shared/form-row.component';
import { Submission } from '../shared/submission';
import { TextInputComponent } from '../shared/text-input.component';
import { SpacesStore } from '../spaces/spaces-store';
import type { EditedNamespace } from './open-dialog';
import { problemOfThePath, startOfAPathIn } from './path-problem';

@Component({
  selector: 'ss-namespace-dialog',
  imports: [DialogFrameComponent, FormRowComponent, TextInputComponent],
  template: `
    <ss-dialog-frame [heading]="existing() ? 'Edit namespace' : 'New namespace'" [subtitle]="existing()?.path ?? ''" [confirmLabel]="existing() ? 'Save' : 'Create'" [isBusy]="submission.isRunning()" [problem]="submission.problem()" (confirm)="save()" (closed)="closed.emit()">
      <div class="fields">
        @if (existing() === undefined) {
          <ss-form-row label="Path" [problem]="submission.onceAttempted(pathProblem())"><ss-text-input [isMonospaced]="true" [(text)]="path" /></ss-form-row>
        }
        <ss-form-row label="Description"><ss-text-input [(text)]="description" /></ss-form-row>
      </div>
    </ss-dialog-frame>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NamespaceDialogComponent {
  private readonly space = inject(SpacesStore).selected;

  readonly submission = new Submission();
  readonly edited = input.required<EditedNamespace>();
  readonly created = output<string>();
  readonly closed = output<void>();
  readonly existing = computed(() => {
    const edited = this.edited();
    return edited.kind === 'existing' ? edited.namespace : undefined;
  });
  readonly path = linkedSignal(() => {
    const edited = this.edited();
    return edited.kind === 'existing' ? edited.namespace.path : startOfAPathIn(edited.inNamespace);
  });
  readonly description = linkedSignal(() => this.existing()?.description ?? '');
  readonly pathProblem = computed(() => (this.existing() === undefined ? problemOfThePath(this.path()) : undefined));

  save(): void {
    this.submission.attempt();
    const [space, existing, path, description] = [this.space(), this.existing(), this.path().trim(), this.description()];
    if (space === undefined || this.pathProblem() !== undefined) return;
    if (existing !== undefined) this.submission.run(() => space.setNamespaces([{ path, description }]), () => this.closed.emit());
    else this.submission.run(() => space.setNamespaces([description === '' ? { path } : { path, description }]), () => this.created.emit(path));
  }
}
