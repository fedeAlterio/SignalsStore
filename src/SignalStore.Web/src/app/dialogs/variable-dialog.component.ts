import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output, signal, viewChild } from '@angular/core';
import type { NewVariable, SpaceClient, Variable, VariableKind, VariableMetadata } from '@signalstore/client';
import { ComputedFormComponent } from '../definitions/computed-form.component';
import { CronJobFormComponent } from '../definitions/cron-job-form.component';
import { DefinitionForm } from '../definitions/definition-form';
import { EffectFormComponent } from '../definitions/effect-form.component';
import { PlainFormComponent } from '../definitions/plain-form.component';
import type { Choice } from '../shared/choice-menu.component';
import { DialogFrameComponent } from '../shared/dialog-frame.component';
import { FormRowComponent } from '../shared/form-row.component';
import { PathsUsedByAScriptComponent } from '../shared/paths-used-by-a-script.component';
import { SegmentedControlComponent } from '../shared/segmented-control.component';
import { Submission } from '../shared/submission';
import { TextInputComponent } from '../shared/text-input.component';
import { TextListInputComponent } from '../shared/text-list-input.component';
import { SpacesStore } from '../spaces/spaces-store';
import { describeType, labelOfKind } from '../values/variable-types';
import type { EditedVariable } from './open-dialog';
import { problemOfThePath, startOfAPathIn } from './path-problem';
import { changeOnlyTheMetadata, defineAgain } from './save-variable';

const kinds: readonly Choice<VariableKind>[] = [
  { value: 'plain', label: labelOfKind.plain, hint: 'Holds the values that are written to it' },
  { value: 'computed', label: labelOfKind.computed, hint: 'A script gives its value' },
  { value: 'effect', label: labelOfKind.effect, hint: 'A script runs when other variables change' },
  { value: 'cronJob', label: labelOfKind.cronJob, hint: 'Fires at the times of a schedule' },
];

@Component({
  selector: 'ss-variable-dialog',
  imports: [ComputedFormComponent, CronJobFormComponent, DialogFrameComponent, EffectFormComponent, FormRowComponent, PathsUsedByAScriptComponent, PlainFormComponent, SegmentedControlComponent, TextInputComponent, TextListInputComponent],
  templateUrl: './variable-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class VariableDialogComponent {
  private readonly space = inject(SpacesStore).selected;
  private readonly form = viewChild<DefinitionForm<unknown>>('form');
  private readonly checked = signal<string | undefined>(undefined);

  readonly kinds = kinds;
  readonly submission = new Submission();
  readonly edited = input.required<EditedVariable>();
  readonly saved = output<string>();
  readonly closed = output<void>();
  readonly existing = computed(() => {
    const edited = this.edited();
    return edited.kind === 'existing' ? edited.variable : undefined;
  });
  private readonly initialMetadata = computed<VariableMetadata>(() => {
    const edited = this.edited();
    return edited.kind === 'existing' ? metadataOf(edited.variable) : { path: startOfAPathIn(edited.inNamespace), description: '', tags: [] };
  });
  readonly path = linkedSignal(() => this.initialMetadata().path);
  readonly description = linkedSignal(() => this.initialMetadata().description);
  readonly tags = linkedSignal(() => this.initialMetadata().tags);
  readonly kind = linkedSignal<VariableKind>(() => this.existing()?.definition.kind ?? 'plain');
  readonly fixedType = computed(() => {
    const definition = this.existing()?.definition;
    return definition?.kind === 'plain' ? describeType(definition.type) : undefined;
  });
  readonly hasAScript = computed(() => this.kind() === 'computed' || this.kind() === 'effect');
  readonly pathProblem = computed(() => (this.existing() === undefined ? problemOfThePath(this.path()) : undefined));
  readonly problem = computed(() => (this.form()?.showsTheRejection() ? undefined : this.submission.problem()));
  readonly success = computed(() => (this.checked() !== undefined && this.checked() === JSON.stringify(this.written()) ? 'The script compiles.' : undefined));
  readonly hasChanges = computed(() => !this.keepsTheDefinition() || JSON.stringify(this.metadata()) !== JSON.stringify(this.initialMetadata()));
  readonly keepsTheDefinition = computed(() => this.form()?.isUntouched() ?? true);
  private readonly metadata = computed<VariableMetadata>(() => ({ path: this.path().trim(), description: this.description(), tags: this.tags() }));
  private readonly written = computed<NewVariable | undefined>(() => {
    const reading = this.form()?.reading();
    return reading?.kind === 'read' && this.pathProblem() === undefined ? { ...this.metadata(), definition: reading.result } : undefined;
  });

  readonly suggestTags = async (text: string): Promise<readonly string[]> => (await this.space()?.searchTags(text, 8)) ?? [];

  check(): void {
    const conflictPolicy = this.existing() === undefined ? 'fail' : 'overwrite';
    this.submit(this.written(), (space, variable) => space.checkVariablesWithoutAddingThem([variable], conflictPolicy), (variable) => this.checked.set(JSON.stringify(variable)));
  }

  save(): void {
    const existing = this.existing();
    const tellThatItIsSaved = ({ path }: { readonly path: string }) => this.saved.emit(path);
    if (existing === undefined) this.submit(this.written(), (space, variable) => space.addVariables([variable], 'fail'), tellThatItIsSaved);
    else if (this.keepsTheDefinition()) this.submit(this.metadata(), (space, metadata) => changeOnlyTheMetadata(space, existing, metadata), tellThatItIsSaved);
    else this.submit(this.written(), (space, variable) => defineAgain(space, existing, variable), tellThatItIsSaved);
  }

  private submit<TWritten>(written: TWritten | undefined, work: (space: SpaceClient, written: TWritten) => Promise<unknown>, whenDone: (written: TWritten) => void): void {
    this.submission.attempt();
    const space = this.space();
    if (space !== undefined && written !== undefined) this.submission.run(() => work(space, written), () => whenDone(written));
  }
}

function metadataOf({ path, description, tags }: Variable): VariableMetadata {
  return { path, description, tags };
}
