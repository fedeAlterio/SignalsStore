import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';
import { IconComponent } from './icon.component';

@Component({
  selector: 'ss-search-field',
  imports: [IconComponent],
  template: `
    <label>
      <ss-icon name="search" />
      <input #field type="search" [placeholder]="name()" [attr.aria-label]="name()" [value]="text()" (input)="text.set(field.value)" />
    </label>
  `,
  styles: `
    :host { width: min(320px, 100%); }
    label { display: flex; align-items: center; gap: 8px; height: 32px; padding: 0 10px; border: 1px solid var(--border-control); color: var(--text-faint); }
    label:focus-within { border-color: var(--focus); box-shadow: 0 0 0 3px var(--focus-ring); }
    input { flex: 1; min-width: 0; padding: 0; border: 0; background: none; color: var(--text); font-size: 0.8125rem; }
    input:focus-visible { box-shadow: none; }
    @media (max-width: 560px) { :host { width: 100%; } }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchFieldComponent {
  readonly name = input.required<string>();
  readonly text = model.required<string>();
}
