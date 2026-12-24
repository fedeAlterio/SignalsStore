import { ChangeDetectionStrategy, Component, ElementRef, computed, input, output, signal, viewChild } from '@angular/core';
import { IconComponent } from './icon.component';
import { PopupDirective } from './popup.directive';

export interface Choice<TValue> {
  readonly value: TValue;
  readonly label: string;
  readonly hint?: string;
  readonly color?: string;
}

const choicesThatNeedAFilter = 10;

@Component({
  selector: 'ss-choice-menu',
  imports: [IconComponent, PopupDirective],
  template: `
    <button #anchor type="button" class="anchor" aria-haspopup="listbox" [attr.aria-label]="name()" [attr.aria-expanded]="popup.isOpen()" [disabled]="isDisabled()" (click)="popup.open()" (keydown)="moveWithTheKeyboard($event, popup)">
      <span class="chosen" [class.muted]="chosenChoice() === undefined" [style.color]="chosenChoice()?.color">{{ chosenChoice()?.label ?? placeholder() }}</span>
      <ss-icon name="chevronDown" [size]="13" />
    </button>
    <div #popup="ssPopup" [ssPopup]="anchor" [hasTheWidthOfItsAnchor]="true" (opened)="startFromTheChosen()">
      @if (hasAFilter()) {
        <input #filterInput class="input filter" type="text" placeholder="Filter" aria-label="Filter" [value]="filter()" (input)="filterBy(filterInput.value)" (keydown)="moveWithTheKeyboard($event, popup)" />
      }
      <div role="listbox" [attr.aria-label]="name()">
        @for (choice of shownChoices(); track choice.value) {
          <button type="button" class="popup__item" role="option" tabindex="-1" [class.popup__item--active]="$index === activeIndex()" [attr.aria-selected]="choice.value === chosen()" (click)="choose(choice, popup)">
            <span [style.color]="choice.color">{{ choice.label }}</span>
            <span class="popup__hint">{{ choice.hint }}</span>
          </button>
        } @empty {
          <p class="nothing muted">Nothing matches</p>
        }
      </div>
    </div>
  `,
  styles: `
    :host { display: block; min-width: 0; }
    .anchor { display: flex; align-items: center; gap: 8px; width: 100%; height: 32px; padding: 0 10px; border: 1px solid var(--border-control); background: var(--bg); font-size: 0.8125rem; text-align: left; }
    .anchor:hover:not(:disabled) { background: var(--bg-hover); }
    .chosen { flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .filter { position: sticky; top: 0; margin-bottom: 4px; background: var(--bg); }
    .nothing { margin: 0; padding: 8px 10px; font-size: 0.8125rem; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChoiceMenuComponent<TValue> {
  private readonly filterInput = viewChild<ElementRef<HTMLInputElement>>('filterInput');

  readonly name = input.required<string>();
  readonly choices = input.required<readonly Choice<TValue>[]>();
  readonly placeholder = input('Choose…');
  readonly isDisabled = input(false);
  readonly chosen = input<TValue>();
  readonly chosenChange = output<TValue>();
  readonly filter = signal('');
  readonly activeIndex = signal(0);
  readonly hasAFilter = computed(() => this.choices().length > choicesThatNeedAFilter);
  readonly chosenChoice = computed(() => this.choices().find(({ value }) => value === this.chosen()));
  readonly shownChoices = computed(() => {
    const filter = this.filter().toLowerCase();
    return this.choices().filter(({ label, hint }) => `${label} ${hint ?? ''}`.toLowerCase().includes(filter));
  });

  startFromTheChosen(): void {
    this.filterBy('');
    this.activeIndex.set(Math.max(0, this.choices().findIndex(({ value }) => value === this.chosen())));
    this.filterInput()?.nativeElement.focus();
  }

  filterBy(filter: string): void {
    this.filter.set(filter);
    this.activeIndex.set(0);
  }

  choose(choice: Choice<TValue>, popup: PopupDirective): void {
    this.chosenChange.emit(choice.value);
    popup.close();
  }

  moveWithTheKeyboard(event: KeyboardEvent, popup: PopupDirective): void {
    const step = { ArrowDown: 1, ArrowUp: -1 }[event.key];
    if (step !== undefined) {
      event.preventDefault();
      if (popup.isOpen()) this.activeIndex.update((index) => Math.min(this.shownChoices().length - 1, Math.max(0, index + step)));
      else popup.open();
    }

    const active = this.shownChoices()[this.activeIndex()];
    if (event.key === 'Enter' && popup.isOpen()) {
      event.preventDefault();
      if (active !== undefined) this.choose(active, popup);
    }
  }
}
