import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output, signal } from '@angular/core';
import type { Action, ActionOutcome, JsonValue, SpaceClient } from '@signalstore/client';
import { ValueInputComponent } from '../definitions/value-input.component';
import { DialogFrameComponent } from '../shared/dialog-frame.component';
import { FormRowComponent } from '../shared/form-row.component';
import { Submission } from '../shared/submission';
import { SpacesStore } from '../spaces/spaces-store';
import { readDraft, startDraftOf } from '../values/value-draft';

@Component({
  selector: 'ss-run-action-dialog',
  imports: [DialogFrameComponent, FormRowComponent, ValueInputComponent],
  template: `
    <ss-dialog-frame heading="Run action" [subtitle]="action().name" confirmLabel="Run" [isBusy]="submission.isRunning()" [hasChanges]="hasChanges()" [problem]="submission.problem()" [success]="submission.isRunning() || submission.problem() !== undefined ? undefined : done()" (confirm)="run()" (closed)="closed.emit()">
      <div class="fields">
        @for (argument of arguments(); track argument.name) {
          <ss-form-row [label]="argument.name" [problem]="submission.onceAttempted(argument.reading.kind === 'problem' ? argument.reading.problem : undefined)">
            <ss-value-input [name]="argument.name" [type]="{ kind: argument.type }" [draft]="argument.draft" (draftChange)="write(argument.name, $event)" />
          </ss-form-row>
        } @empty {
          <p class="muted">This action has no parameters.</p>
        }
      </div>
    </ss-dialog-frame>
  `,
  styles: 'p { margin: 0; }',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RunActionDialogComponent {
  private readonly space = inject(SpacesStore).selected;

  readonly submission = new Submission();
  readonly action = input.required<Action>();
  readonly closed = output<void>();
  readonly done = signal<string | undefined>(undefined);
  private readonly parameters = computed(() => this.action().definition.parameters ?? []);
  private readonly startDrafts = computed<ReadonlyMap<string, string>>(() => new Map(this.parameters().map(({ name, type }) => [name, startDraftOf({ kind: type })])));
  private readonly drafts = linkedSignal(() => this.startDrafts());
  readonly hasChanges = computed(() => this.done() === undefined && [...this.drafts()].some(([name, draft]) => draft !== this.startDrafts().get(name)));
  readonly arguments = computed(() =>
    this.parameters().map(({ name, type }) => {
      const draft = this.drafts().get(name) ?? '';
      return { name, type, draft, reading: readDraft(draft, { kind: type }) };
    }),
  );

  write(name: string, draft: string): void {
    this.drafts.update((drafts) => new Map(drafts).set(name, draft));
    this.done.set(undefined);
  }

  run(): void {
    this.submission.attempt();
    const [space, written] = [this.space(), this.arguments().flatMap(({ name, reading }) => (reading.kind === 'value' ? [[name, reading.value] as const] : []))];
    if (space === undefined || written.length < this.parameters().length) return;
    this.submission.run(() => runOrThrow(space, this.action().name, Object.fromEntries(written)), (changed) => this.done.set(descriptionOf(changed)));
  }
}

async function runOrThrow(space: SpaceClient, action: string, writtenArguments: Readonly<Record<string, JsonValue>>): Promise<readonly string[]> {
  const [outcome] = await space.invokeActions([{ action, arguments: writtenArguments }]);
  if (outcome?.kind === 'applied') return outcome.changed;
  throw new Error(reasonOf(outcome));
}

function reasonOf(outcome: Exclude<ActionOutcome, { readonly kind: 'applied' }> | undefined): string {
  switch (outcome?.kind) {
    case 'rejected':
    case 'failed':
      return outcome.message;
    case 'superseded':
      return 'A more recent run of this action took its place.';
    default:
      return 'This action no longer exists.';
  }
}

function descriptionOf(changed: readonly string[]): string {
  return changed.length === 0 ? 'Done: no value changed.' : `Done. Changed: ${changed.join(', ')}.`;
}
