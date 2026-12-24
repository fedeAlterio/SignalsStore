import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import type { VariableDefinition } from '@signalstore/client';
import { CodeEditorComponent } from '../code-editor/code-editor.component';
import { FormRowComponent } from '../shared/form-row.component';
import { isTheNameOfANumber, namesOfSimpleTypes } from '../values/variable-types';
import { computedDraftOf, readComputed, type ComputedDraft } from './definition-drafts';
import { DefinitionForm } from './definition-form';
import { ScriptOriginComponent } from './script-origin.component';
import { TypeEditorComponent } from './type-editor.component';
import { UnitPickerComponent } from './unit-picker.component';

@Component({
  selector: 'ss-computed-form',
  imports: [CodeEditorComponent, FormRowComponent, ScriptOriginComponent, TypeEditorComponent, UnitPickerComponent],
  template: `
    <ss-script-origin kind="computedBody" [problems]="problems()" [draft]="draft().script" (draftChange)="change({ script: $event })" />
    @if (draft().script.from === 'inline') {
      <ss-form-row label="Type" [problem]="problems().type">
        <ss-type-editor [names]="names" [draft]="draft().type" (draftChange)="change({ type: $event })" />
      </ss-form-row>
    }
    @if (canHaveAUnit()) {
      <ss-form-row label="Unit"><ss-unit-picker [semantics]="draft().semantics" (semanticsChange)="change({ semantics: $event })" /></ss-form-row>
    }
    @if (draft().script.from === 'inline') {
      <ss-code-editor name="C# expression, or statements with return" [lines]="10" [problems]="codeProblems()" [suggestVariables]="suggestVariables" [code]="draft().script.source" (codeChange)="change({ script: { ...draft().script, source: $event } })" />
    }
  `,
  host: { class: 'fields' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ComputedFormComponent extends DefinitionForm<ComputedDraft> {
  readonly names = namesOfSimpleTypes;
  override readonly showsTheRejection = computed(() => this.draft().script.from === 'inline');
  readonly initial = input<VariableDefinition>();
  readonly initialDraft = computed(() => computedDraftOf(this.initial()));
  readonly reading = computed(() => readComputed(this.draft()));
  readonly canHaveAUnit = computed(() => this.draft().script.from === 'function' || isTheNameOfANumber(this.draft().type.name));
}
