import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import type { Choice } from './choice-menu.component';

@Component({
  selector: 'ss-segmented-control',
  template: `
    @for (choice of choices(); track choice.value) {
      <button type="button" role="radio" class="segment" [class.segment--chosen]="choice.value === chosen()" [attr.aria-checked]="choice.value === chosen()" [title]="choice.hint ?? ''" (click)="chosenChange.emit(choice.value)">{{ choice.label }}</button>
    }
  `,
  styles: `
    :host { display: inline-flex; width: max-content; max-width: 100%; border: 1px solid var(--border-control); }
    .segment { height: 30px; padding: 0 14px; border: 0; background: transparent; color: var(--text-secondary); font-size: 0.8125rem; }
    .segment + .segment { border-left: 1px solid var(--border); }
    .segment:hover { background: var(--bg-hover); }
    .segment--chosen { background: var(--bg-active); color: var(--text); }
  `,
  host: { role: 'radiogroup', '[attr.aria-label]': 'name()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SegmentedControlComponent<TValue> {
  readonly name = input.required<string>();
  readonly choices = input.required<readonly Choice<TValue>[]>();
  readonly chosen = input<TValue>();
  readonly chosenChange = output<TValue>();
}
