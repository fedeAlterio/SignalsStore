import { ChangeDetectionStrategy, Component, model } from '@angular/core';
import { IconComponent } from '../shared/icon.component';
import { TextInputComponent } from '../shared/text-input.component';
import { TypePickerComponent } from '../values/type-picker.component';
import type { ActionParameter } from './action-draft';

const namesOfTypes: readonly ActionParameter['type'][] = ['float', 'integer', 'boolean', 'string', 'json'];

@Component({
  selector: 'ss-action-parameters-input',
  imports: [IconComponent, TextInputComponent, TypePickerComponent],
  template: `
    @for (parameter of parameters(); track $index) {
      <div class="parameter">
        <ss-text-input placeholder="Name" [name]="'Parameter ' + ($index + 1)" [isMonospaced]="true" [text]="parameter.name" (textChange)="change($index, { name: $event })" />
        <ss-type-picker class="type" [name]="'Type of parameter ' + ($index + 1)" [names]="namesOfTypes" [chosen]="parameter.type" (chosenChange)="change($index, { type: $event })" />
        <button type="button" class="icon-button icon-button--danger" [attr.aria-label]="'Remove parameter ' + ($index + 1)" (click)="remove($index)"><ss-icon name="delete" /></button>
      </div>
    }
    <button type="button" class="button add" (click)="add()"><ss-icon name="add" />Add parameter</button>
  `,
  styles: `
    :host { display: flex; flex-direction: column; gap: 6px; }
    .parameter { display: flex; align-items: center; gap: 8px; }
    .type { flex: none; width: 140px; }
    .add { align-self: flex-start; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ActionParametersInputComponent {
  readonly namesOfTypes = namesOfTypes;
  readonly parameters = model.required<readonly ActionParameter[]>();

  add(): void {
    this.parameters.update((parameters) => [...parameters, { name: '', type: 'float' }]);
  }

  change(changedIndex: number, change: Partial<ActionParameter>): void {
    this.parameters.update((parameters) => parameters.map((parameter, index) => (index === changedIndex ? { ...parameter, ...change } : parameter)));
  }

  remove(removedIndex: number): void {
    this.parameters.update((parameters) => parameters.filter((_, index) => index !== removedIndex));
  }
}
