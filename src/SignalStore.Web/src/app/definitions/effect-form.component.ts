import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import type { VariableDefinition } from '@signalstore/client';
import { CodeEditorComponent } from '../code-editor/code-editor.component';
import { ChoiceMenuComponent, type Choice } from '../shared/choice-menu.component';
import { FormRowComponent } from '../shared/form-row.component';
import { SegmentedControlComponent } from '../shared/segmented-control.component';
import { TextListInputComponent } from '../shared/text-list-input.component';
import { TextInputComponent } from '../shared/text-input.component';
import { effectDraftOf, readEffect, type EffectDraft } from './definition-drafts';
import { DefinitionForm } from './definition-form';
import { ScriptOriginComponent } from './script-origin.component';

const starts: readonly Choice<EffectDraft['start']>[] = [{ value: 'immediate', label: 'At once' }, { value: 'atTheFirstChange', label: 'At the first change' }];
const pacings: readonly Choice<EffectDraft['pacing']>[] = [
  { value: 'none', label: 'At every change' },
  { value: 'throttled', label: 'At most once per window' },
  { value: 'debounced', label: 'After a quiet window' },
];
const edges: readonly Choice<EffectDraft['edges']>[] = [
  { value: 'leadingAndTrailing', label: 'At the start and end of the window' },
  { value: 'leading', label: 'At the start of the window' },
  { value: 'trailing', label: 'At the end of the window' },
];

@Component({
  selector: 'ss-effect-form',
  imports: [ChoiceMenuComponent, CodeEditorComponent, FormRowComponent, ScriptOriginComponent, SegmentedControlComponent, TextInputComponent, TextListInputComponent],
  template: `
    <ss-script-origin kind="effectBody" [problems]="problems()" [draft]="draft().script" (draftChange)="change({ script: $event })" />
    @if (draft().script.from === 'inline') {
      <ss-form-row label="Runs when" [problem]="problems().dependsOn">
        <ss-text-list-input name="Runs when" placeholder="Add a variable that makes it run" [suggest]="suggestPaths" [texts]="draft().dependsOn" (textsChange)="change({ dependsOn: $event })" />
      </ss-form-row>
    }
    <ss-form-row label="First run">
      <ss-segmented-control name="First run" [choices]="starts" [chosen]="draft().start" (chosenChange)="change({ start: $event })" />
    </ss-form-row>
    <ss-form-row label="Pace">
      <ss-choice-menu name="Pace" [choices]="pacings" [chosen]="draft().pacing" (chosenChange)="change({ pacing: $event })" />
    </ss-form-row>
    @if (draft().pacing !== 'none') {
      <ss-form-row label="Window" [problem]="problems().window">
        <ss-text-input [isMonospaced]="true" [text]="draft().window" (textChange)="change({ window: $event })" />
      </ss-form-row>
    }
    @if (draft().pacing === 'throttled') {
      <ss-form-row label="Runs">
        <ss-choice-menu name="Runs" [choices]="edges" [chosen]="draft().edges" (chosenChange)="change({ edges: $event })" />
      </ss-form-row>
    }
    @if (draft().script.from === 'inline') {
      <ss-code-editor name="C# statements" [lines]="10" [problems]="codeProblems()" [suggestVariables]="suggestVariables" [code]="draft().script.source" (codeChange)="change({ script: { ...draft().script, source: $event } })" />
    }
  `,
  host: { class: 'fields' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EffectFormComponent extends DefinitionForm<EffectDraft> {
  readonly starts = starts;
  readonly pacings = pacings;
  readonly edges = edges;
  override readonly showsTheRejection = computed(() => this.draft().script.from === 'inline');
  readonly initial = input<VariableDefinition>();
  readonly initialDraft = computed(() => effectDraftOf(this.initial()));
  readonly reading = computed(() => readEffect(this.draft()));
}
