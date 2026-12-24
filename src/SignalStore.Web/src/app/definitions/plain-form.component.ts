import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import type { VariableType } from '@signalstore/client';
import { FormRowComponent } from '../shared/form-row.component';
import { startDraftOf } from '../values/value-draft';
import { isTheNameOfANumber, namesOfPlainTypes } from '../values/variable-types';
import { newPlainDraft, readPlain, type PlainDraft } from './definition-drafts';
import { DefinitionForm } from './definition-form';
import { readType, type TypeDraft } from './type-draft';
import { TypeEditorComponent } from './type-editor.component';
import { UnitPickerComponent } from './unit-picker.component';
import { ValueInputComponent } from './value-input.component';

@Component({
  selector: 'ss-plain-form',
  imports: [FormRowComponent, TypeEditorComponent, UnitPickerComponent, ValueInputComponent],
  template: `
    <ss-form-row label="Type" [problem]="problems().type">
      <ss-type-editor [names]="names" [draft]="draft().type" (draftChange)="changeTheType($event)" />
    </ss-form-row>
    @if (type(); as type) {
      @if (isTheNameOfANumber(type.kind)) {
        <ss-form-row label="Unit"><ss-unit-picker [semantics]="draft().semantics" (semanticsChange)="change({ semantics: $event })" /></ss-form-row>
      }
      <ss-form-row label="Start value" [problem]="problems().startValue">
        <ss-value-input name="Start value" [type]="type" [draft]="draft().startValue" (draftChange)="change({ startValue: $event })" />
      </ss-form-row>
    }
  `,
  host: { class: 'fields' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PlainFormComponent extends DefinitionForm<PlainDraft> {
  readonly names = namesOfPlainTypes;
  readonly isTheNameOfANumber = isTheNameOfANumber;
  readonly initialDraft = signal(newPlainDraft);
  readonly reading = computed(() => readPlain(this.draft()));
  readonly type = computed(() => typeIn(this.draft().type));

  changeTheType(type: TypeDraft): void {
    const read = typeIn(type);
    this.change({ type, ...(read === undefined || type.name === this.draft().type.name ? {} : { startValue: startDraftOf(read) }) });
  }
}

function typeIn(draft: TypeDraft): VariableType | undefined {
  const reading = readType(draft);
  return reading.kind === 'read' ? reading.result : undefined;
}
