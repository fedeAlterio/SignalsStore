import { ChangeDetectionStrategy, Component, computed, inject, input, model } from '@angular/core';
import { FormRowComponent } from './form-row.component';

@Component({
  selector: 'ss-text-input',
  template: `<input #field class="input" autocomplete="off" [class.input--mono]="isMonospaced()" [type]="type()" [attr.aria-label]="accessibleName()" [placeholder]="placeholder()" [value]="text()" (input)="text.set(field.value)" />`,
  styles: ':host { display: block; flex: 1; min-width: 0; }',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TextInputComponent {
  private readonly row = inject(FormRowComponent, { optional: true });

  readonly name = input<string>();
  readonly type = input<'text' | 'password'>('text');
  readonly placeholder = input('');
  readonly isMonospaced = input(false);
  readonly text = model.required<string>();
  readonly accessibleName = computed(() => this.name() ?? this.row?.label());
}
