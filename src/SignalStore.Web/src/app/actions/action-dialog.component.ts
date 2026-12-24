import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output } from '@angular/core';
import type { Action } from '@signalstore/client';
import { CodeEditorComponent } from '../code-editor/code-editor.component';
import { pathsSuggestedInAScript, pathsThatMatch } from '../definitions/paths-that-match';
import { problemsOf } from '../definitions/reading';
import { ChoiceMenuComponent, type Choice } from '../shared/choice-menu.component';
import { DialogFrameComponent } from '../shared/dialog-frame.component';
import { FormRowComponent } from '../shared/form-row.component';
import { PathsUsedByAScriptComponent } from '../shared/paths-used-by-a-script.component';
import { SegmentedControlComponent } from '../shared/segmented-control.component';
import { Submission } from '../shared/submission';
import { TextInputComponent } from '../shared/text-input.component';
import { SpacesStore } from '../spaces/spaces-store';
import { actionDraftOf, readAction, type ActionDraft } from './action-draft';
import { ActionParametersInputComponent } from './action-parameters-input.component';
import { problemsOfTheCondition, problemsOfTheSource } from './action-rejection';
import { ActionsStore } from './actions-store';

export type EditedAction = { readonly kind: 'new' } | { readonly kind: 'existing'; readonly action: Action };

const runs: readonly Choice<ActionDraft['runs']>[] = [{ value: 'always', label: 'Always' }, { value: 'onlyWhen', label: 'Only when' }];
const coalescings: readonly Choice<ActionDraft['coalescing']>[] = [
  { value: 'everyInvocationRuns', label: 'Every one runs' },
  { value: 'latestInvocationPerCaller', label: 'Only the latest of each caller runs' },
];

@Component({
  selector: 'ss-action-dialog',
  imports: [ActionParametersInputComponent, ChoiceMenuComponent, CodeEditorComponent, DialogFrameComponent, FormRowComponent, SegmentedControlComponent, TextInputComponent, PathsUsedByAScriptComponent],
  templateUrl: './action-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ActionDialogComponent {
  private readonly space = inject(SpacesStore).selected;
  private readonly actions = inject(ActionsStore);

  readonly runs = runs;
  readonly coalescings = coalescings;
  readonly submission = new Submission();
  readonly edited = input.required<EditedAction>();
  readonly closed = output<void>();
  readonly existing = computed(() => {
    const edited = this.edited();
    return edited.kind === 'existing' ? edited.action : undefined;
  });
  private readonly initialDraft = computed(() => actionDraftOf(this.existing()));
  readonly draft = linkedSignal(() => this.initialDraft());
  readonly hasChanges = computed(() => JSON.stringify(this.draft()) !== JSON.stringify(this.initialDraft()));
  private readonly reading = computed(() => readAction(this.draft()));
  readonly problems = computed(() => this.submission.onceAttempted(problemsOf(this.reading())) ?? {});
  readonly problemOfTheCondition = computed(() => problemsOfTheCondition(this.submission.problem() ?? ''));
  readonly codeProblems = computed(() => {
    const { source } = this.problems();
    return source === undefined ? problemsOfTheSource(this.submission.problem() ?? '') : [{ message: source }];
  });

  readonly suggestVariables = (text: string): Promise<readonly string[]> => pathsThatMatch(this.space(), text, pathsSuggestedInAScript);

  change(change: Partial<ActionDraft>): void {
    this.draft.update((draft) => ({ ...draft, ...change }));
  }

  save(): void {
    this.submission.attempt();
    const [reading, existing] = [this.reading(), this.existing()];
    if (reading.kind === 'problems') return;
    this.submission.run(() => (existing === undefined ? this.actions.add(reading.result) : this.actions.change(existing, reading.result)), () => this.closed.emit());
  }
}
