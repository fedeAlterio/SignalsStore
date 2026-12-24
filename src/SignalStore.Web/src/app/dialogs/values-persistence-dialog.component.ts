import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import type { SpaceClient, ValuesPersistenceInUse, ValuesPersistencePolicy } from '@signalstore/client';
import { catchError, defer, map, of, startWith, switchMap, type Observable } from 'rxjs';
import { ChoiceMenuComponent, type Choice } from '../shared/choice-menu.component';
import { DialogFrameComponent } from '../shared/dialog-frame.component';
import { FormRowComponent } from '../shared/form-row.component';
import { Submission } from '../shared/submission';
import { TextInputComponent } from '../shared/text-input.component';
import { messageOf } from '../signal-store/message-of';
import { SpacesStore } from '../spaces/spaces-store';
import { readDraft } from '../values/value-draft';

type SavingChoice = ValuesPersistencePolicy | { readonly kind: 'sameAsAbove' };
type PersistenceReading = { readonly kind: 'loading' } | { readonly kind: 'failed'; readonly problem: string } | { readonly kind: 'read'; readonly choice: SavingChoice };

const usualInterval = '00:05:00';
const policies: readonly Choice<SavingChoice['kind']>[] = [
  { value: 'everyInterval', label: 'At intervals' },
  { value: 'onEveryChange', label: 'At every change' },
  { value: 'onlyOnDeactivation', label: 'Only when the namespace goes to sleep' },
];
const sameAsAbove: Choice<SavingChoice['kind']> = { value: 'sameAsAbove', label: 'As the namespace above' };

@Component({
  selector: 'ss-values-persistence-dialog',
  imports: [ChoiceMenuComponent, DialogFrameComponent, FormRowComponent, TextInputComponent],
  template: `
    <ss-dialog-frame heading="Saving of the values" [subtitle]="namespacePath() ?? 'Whole space'" [isBusy]="submission.isRunning() || chosen() === undefined" [problem]="submission.problem() ?? readingProblem()" (confirm)="save()" (closed)="closed.emit()">
      <div class="fields">
        <ss-form-row label="Saved" hint="Values not saved yet are lost if the server stops abruptly.">
          <ss-choice-menu name="Saved" placeholder="Loading…" [choices]="choices()" [isDisabled]="chosen() === undefined" [chosen]="chosen()" (chosenChange)="chosen.set($event)" />
        </ss-form-row>
        @if (chosen() === 'everyInterval') {
          <ss-form-row label="Interval" [problem]="submission.onceAttempted(intervalProblem())"><ss-text-input [isMonospaced]="true" [(text)]="interval" /></ss-form-row>
        }
      </div>
    </ss-dialog-frame>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ValuesPersistenceDialogComponent {
  private readonly space = inject(SpacesStore).selected;

  readonly submission = new Submission();
  readonly namespacePath = input<string>();
  readonly closed = output<void>();
  private readonly target = computed(() => ({ space: this.space(), path: this.namespacePath() }));
  private readonly reading = toSignal(toObservable(this.target).pipe(switchMap(({ space, path }) => readingsOf(space, path))), { initialValue: { kind: 'loading' } as const });
  private readonly choiceInUse = computed(() => {
    const reading = this.reading();
    return reading.kind === 'read' ? reading.choice : undefined;
  });
  readonly chosen = linkedSignal(() => this.choiceInUse()?.kind);
  readonly interval = linkedSignal(() => {
    const inUse = this.choiceInUse();
    return inUse?.kind === 'everyInterval' ? inUse.interval : usualInterval;
  });
  readonly choices = computed(() => (this.namespacePath() === undefined ? policies : [sameAsAbove, ...policies]));
  readonly readingProblem = computed(() => {
    const reading = this.reading();
    return reading.kind === 'failed' ? reading.problem : undefined;
  });
  readonly intervalProblem = computed(() => {
    const reading = readDraft(this.interval(), { kind: 'timeSpan' });
    return this.chosen() === 'everyInterval' && reading.kind === 'problem' ? reading.problem : undefined;
  });

  save(): void {
    this.submission.attempt();
    const [{ space, path }, kind] = [this.target(), this.chosen()];
    if (space === undefined || kind === undefined || this.intervalProblem() !== undefined) return;
    const choice: SavingChoice = kind === 'everyInterval' ? { kind, interval: this.interval().trim() } : { kind };
    this.submission.run(() => (path === undefined ? saveForTheSpace(space, choice) : saveForTheNamespace(space, path, choice)), () => this.closed.emit());
  }
}

function readingsOf(space: SpaceClient | undefined, path: string | undefined): Observable<PersistenceReading> {
  if (space === undefined) return of({ kind: 'loading' });
  return defer(() => (path === undefined ? space.readValuesPersistenceOfTheSpace() : space.readValuesPersistenceOf(path))).pipe(
    map((inUse): PersistenceReading => ({ kind: 'read', choice: choiceIn(inUse, path) })),
    startWith<PersistenceReading>({ kind: 'loading' }),
    catchError((error: unknown) => of<PersistenceReading>({ kind: 'failed', problem: messageOf(error) })),
  );
}

function choiceIn({ policy, chosenByNamespace }: ValuesPersistenceInUse, path: string | undefined): SavingChoice {
  return path === undefined || chosenByNamespace === path ? policy : { kind: 'sameAsAbove' };
}

async function saveForTheSpace(space: SpaceClient, choice: SavingChoice): Promise<void> {
  if (choice.kind !== 'sameAsAbove') await space.setValuesPersistenceOfTheSpace(choice);
}

function saveForTheNamespace(space: SpaceClient, path: string, choice: SavingChoice): Promise<void> {
  return choice.kind === 'sameAsAbove' ? space.letTheNamespaceFollowTheValuesPersistenceAboveIt(path) : space.setValuesPersistenceOf(path, choice);
}
