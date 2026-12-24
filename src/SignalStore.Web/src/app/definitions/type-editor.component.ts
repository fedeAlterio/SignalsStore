import { ChangeDetectionStrategy, Component, computed, input, model } from '@angular/core';
import type { VariableTypeName } from '@signalstore/client';
import { TextInputComponent } from '../shared/text-input.component';
import { TypePickerComponent } from '../values/type-picker.component';
import { describeType, namesOfSimpleTypes, isTheNameOfASimpleType } from '../values/variable-types';
import type { TypeDraft } from './type-draft';

@Component({
  selector: 'ss-type-editor',
  imports: [TextInputComponent, TypePickerComponent],
  template: `
    <ss-type-picker name="Type" [names]="names()" [chosen]="draft().name" (chosenChange)="change({ name: $event })" />
    @switch (draft().name) {
      @case ('rangedFloat') {
        <div class="range">
          <ss-text-input name="Minimum" placeholder="Minimum" [text]="draft().min" (textChange)="change({ min: $event })" />
          <span class="muted">to</span>
          <ss-text-input name="Maximum" placeholder="Maximum" [text]="draft().max" (textChange)="change({ max: $event })" />
        </div>
      }
      @case ('stringUnion') {
        <textarea #values class="input" aria-label="Allowed values" placeholder="One allowed value per line" [value]="draft().allowedValues" (input)="change({ allowedValues: values.value })"></textarea>
      }
      @case ('array') {
        <ss-type-picker name="Type of the elements" [names]="namesOfSimpleTypes" [chosen]="draft().element.kind" [chosenLabel]="labelOfTheElement()" (chosenChange)="changeTheElement($event)" />
      }
    }
  `,
  styles: `
    :host { display: flex; flex-direction: column; gap: 6px; }
    .range { display: flex; align-items: center; gap: 8px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TypeEditorComponent {
  readonly names = input.required<readonly VariableTypeName[]>();
  readonly draft = model.required<TypeDraft>();
  readonly namesOfSimpleTypes = namesOfSimpleTypes;
  readonly labelOfTheElement = computed(() => describeType(this.draft().element));

  change(change: Partial<TypeDraft>): void {
    this.draft.update((draft) => ({ ...draft, ...change }));
  }

  changeTheElement(kind: VariableTypeName): void {
    if (isTheNameOfASimpleType(kind)) this.change({ element: { kind } });
  }
}
