import { ChangeDetectionStrategy, Component, computed, input, model } from '@angular/core';
import type { VariableType } from '@signalstore/client';
import { CodeEditorComponent } from '../code-editor/code-editor.component';
import { ChoiceMenuComponent } from '../shared/choice-menu.component';
import { SegmentedControlComponent } from '../shared/segmented-control.component';
import { TextInputComponent } from '../shared/text-input.component';

const booleanChoices = [{ value: 'false', label: 'false' }, { value: 'true', label: 'true' }];

@Component({
  selector: 'ss-value-input',
  imports: [ChoiceMenuComponent, CodeEditorComponent, SegmentedControlComponent, TextInputComponent],
  template: `
    @switch (type().kind) {
      @case ('boolean') {
        <ss-segmented-control [name]="name()" [choices]="booleanChoices" [chosen]="draft()" (chosenChange)="draft.set($event)" />
      }
      @case ('stringUnion') {
        <ss-choice-menu [name]="name()" [choices]="allowedValues()" [chosen]="draft()" (chosenChange)="draft.set($event)" />
      }
      @case ('string') {
        <textarea #text class="input" [attr.aria-label]="name()" [value]="draft()" (input)="draft.set(text.value)"></textarea>
      }
      @case ('color') {
        <div class="color">
          <span class="swatch" [style.background]="draft()"></span>
          <ss-text-input [name]="name()" [isMonospaced]="true" [(text)]="draft" />
        </div>
      }
      @default {
        @if (isJson()) {
          <ss-code-editor [name]="name()" language="json" [(code)]="draft" />
        } @else {
          <ss-text-input [name]="name()" [isMonospaced]="true" [(text)]="draft" />
        }
      }
    }
  `,
  styles: `
    .color { display: flex; gap: 8px; }
    .swatch { flex: none; width: 32px; height: 32px; border: 1px solid var(--border-control); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ValueInputComponent {
  readonly booleanChoices = booleanChoices;
  readonly name = input('Value');
  readonly type = input.required<VariableType>();
  readonly draft = model.required<string>();
  readonly isJson = computed(() => ['json', 'array', 'vector3D', 'quaternion', 'matrix3', 'matrix4'].includes(this.type().kind));
  readonly allowedValues = computed(() => {
    const type = this.type();
    return type.kind === 'stringUnion' ? type.allowedValues.map((value) => ({ value, label: value })) : [];
  });
}
