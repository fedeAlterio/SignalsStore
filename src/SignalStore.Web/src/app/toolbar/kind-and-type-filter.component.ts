import { ChangeDetectionStrategy, Component, computed, model } from '@angular/core';
import type { VariableKind, VariableTypeName } from '@signalstore/client';
import { IconComponent } from '../shared/icon.component';
import { PillGroupComponent } from '../shared/pill-group.component';
import { PillComponent } from '../shared/pill.component';
import { PopupDirective } from '../shared/popup.directive';
import { colorOfType } from '../values/color-of-type';
import { describeChosenTypes, familiesOfPlainTypes, isWholeFamilyChosen, withTheFamilyToggled } from '../values/type-families';
import { labelOfKind, labelOfType, namesOfPlainTypes } from '../values/variable-types';

@Component({
  selector: 'ss-kind-and-type-filter',
  imports: [IconComponent, PillComponent, PillGroupComponent, PopupDirective],
  templateUrl: './kind-and-type-filter.component.html',
  styleUrl: './kind-and-type-filter.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class KindAndTypeFilterComponent {
  readonly everyKind = Object.keys(labelOfKind) as VariableKind[];
  readonly families = familiesOfPlainTypes;
  readonly numberOfTypes = namesOfPlainTypes.length;
  readonly labelOfKind = labelOfKind;
  readonly labelOfType = labelOfType;
  readonly colorOfType = colorOfType;
  readonly isWholeFamilyChosen = isWholeFamilyChosen;
  readonly withTheFamilyToggled = withTheFamilyToggled;

  readonly kinds = model.required<readonly VariableKind[]>();
  readonly types = model.required<readonly VariableTypeName[]>();
  readonly isFiltering = computed(() => this.kinds().length > 0 || this.types().length > 0);
  readonly label = computed(() => {
    const kinds = this.kinds().map((kind) => labelOfKind[kind]).join(', ');
    if (kinds === '') return describeChosenTypes(this.types());
    return this.types().length === 0 ? kinds : `${kinds} · ${describeChosenTypes(this.types())}`;
  });

  toggleTheKind(kind: VariableKind): void {
    this.kinds.update((kinds) => withOneToggled(kinds, kind));
  }

  toggleTheType(type: VariableTypeName): void {
    this.types.update((types) => withOneToggled(types, type));
  }

  clear(): void {
    this.kinds.set([]);
    this.types.set([]);
  }
}

function withOneToggled<TValue>(chosen: readonly TValue[], value: TValue): readonly TValue[] {
  return chosen.includes(value) ? chosen.filter((other) => other !== value) : [...chosen, value];
}
