import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import type { VariableSemantics } from '@signalstore/client';
import { ChoiceMenuComponent } from '../shared/choice-menu.component';
import { MeasurementUnits } from './measurement-units';
import { withTheChosen } from './unit-choices';

@Component({
  selector: 'ss-unit-picker',
  imports: [ChoiceMenuComponent],
  template: `<ss-choice-menu name="Unit" [choices]="shown().choices" [chosen]="shown().chosen" (chosenChange)="semanticsChange.emit($event)" />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UnitPickerComponent {
  private readonly units = inject(MeasurementUnits);

  readonly semantics = input.required<VariableSemantics | undefined>();
  readonly semanticsChange = output<VariableSemantics | undefined>();
  readonly shown = computed(() => withTheChosen(this.units.choices(), this.semantics()));
}
