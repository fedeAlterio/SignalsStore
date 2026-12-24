import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, input, output } from '@angular/core';
import type { VariableTypeName } from '@signalstore/client';
import { IconComponent } from '../shared/icon.component';
import { PillGroupComponent } from '../shared/pill-group.component';
import { PillComponent } from '../shared/pill.component';
import { PopupDirective } from '../shared/popup.directive';
import { colorOfType } from './color-of-type';
import { familiesWithOnly } from './type-families';
import { labelOfType } from './variable-types';

@Component({
  selector: 'ss-type-picker',
  imports: [IconComponent, PillComponent, PillGroupComponent, PopupDirective],
  template: `
    <button #anchor type="button" class="anchor" aria-haspopup="dialog" [attr.aria-label]="name() + ': ' + shownLabel()" [attr.aria-expanded]="popup.isOpen()" (pointerdown)="popup.noticeThePressOfItsAnchor()" (click)="popup.toggle($event)">
      <span class="chosen" [style.color]="colorOfType[chosen()]">{{ shownLabel() }}</span>
      <ss-icon name="chevronDown" [size]="13" />
    </button>
    <div #popup="ssPopup" class="panel" role="dialog" [attr.aria-label]="name()" [ssPopup]="anchor" (opened)="focusTheChosen()">
      @for (family of families(); track family.label) {
        <ss-pill-group [label]="family.label">
          @for (type of family.types; track type) {
            <button ssPill [isOn]="type === chosen()" [color]="colorOfType[type]" (click)="choose(type, popup)">{{ labelOfType[type] }}</button>
          }
        </ss-pill-group>
      }
    </div>
  `,
  styles: `
    :host { display: block; min-width: 0; }
    .anchor { display: flex; align-items: center; gap: 8px; width: 100%; height: 32px; padding: 0 10px; border: 1px solid var(--border-control); background: var(--bg); font-size: 0.8125rem; text-align: left; }
    .anchor:hover { background: var(--bg-hover); }
    .chosen { flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .panel { width: 480px; max-width: calc(100vw - 24px); padding: 6px 0; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TypePickerComponent<TName extends VariableTypeName> {
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  readonly labelOfType = labelOfType;
  readonly colorOfType = colorOfType;

  readonly name = input.required<string>();
  readonly names = input.required<readonly TName[]>();
  readonly chosen = input.required<VariableTypeName>();
  readonly chosenLabel = input<string>();
  readonly chosenChange = output<TName>();
  readonly families = computed(() => familiesWithOnly(this.names()));
  readonly shownLabel = computed(() => this.chosenLabel() ?? labelOfType[this.chosen()]);

  choose(type: TName, popup: PopupDirective): void {
    popup.close();
    if (type !== this.chosen()) this.chosenChange.emit(type);
  }

  focusTheChosen(): void {
    (this.element.querySelector<HTMLElement>('.panel [aria-pressed="true"]') ?? this.element.querySelector<HTMLElement>('.panel button'))?.focus();
  }
}
