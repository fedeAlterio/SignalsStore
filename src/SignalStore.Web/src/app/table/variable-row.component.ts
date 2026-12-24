import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import type { Variable, VariableKind, VariableType } from '@signalstore/client';
import { IconComponent } from '../shared/icon.component';
import { textOfInstant, textOfValue } from '../values/value-text';
import { colorOfType } from '../values/color-of-type';
import { describeType, labelOfKind, unitOf } from '../values/variable-types';
import { indentationOf } from './indentation';
import { VariableActions } from './variable-actions';

@Component({
  selector: 'ss-variable-row',
  imports: [IconComponent],
  templateUrl: './variable-row.component.html',
  styleUrls: ['./row.scss', './table-row.scss'],
  host: { role: 'row' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class VariableRowComponent {
  readonly actions = inject(VariableActions);
  readonly name = input.required<string>();
  readonly path = input.required<string>();
  readonly kind = input.required<VariableKind>();
  readonly type = input<VariableType>();
  readonly indentation = input(indentationOf(0));
  readonly variable = input<Variable>();
  readonly nameOfTheKind = computed(() => labelOfKind[this.kind()]);
  readonly typeText = computed(() => {
    const type = this.type();
    return type === undefined ? '' : describeType(type);
  });
  readonly typeColor = computed(() => {
    const type = this.type();
    return type && colorOfType[type.kind];
  });
  readonly valueText = computed(() => {
    const variable = this.variable();
    return variable === undefined ? '' : textOfValue(variable.value, this.type());
  });
  readonly color = computed(() => (this.type()?.kind === 'color' ? this.valueText() : undefined));
  readonly unit = computed(() => {
    const variable = this.variable();
    return variable && unitOf(variable);
  });
  readonly changedAt = computed(() => {
    const variable = this.variable();
    return variable === undefined ? '' : textOfInstant(variable.valueChangedAt);
  });
}
