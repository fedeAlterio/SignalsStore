import type { MeasurementUnit, VariableSemantics } from '@signalstore/client';
import type { Choice } from '../shared/choice-menu.component';
import { symbolOfUnit } from '../values/symbol-of-unit';

export type UnitChoice = Choice<VariableSemantics | undefined>;

const noUnit: UnitChoice = { value: undefined, label: 'No unit' };

export function unitChoicesOf(units: readonly MeasurementUnit[]): readonly UnitChoice[] {
  return [noUnit, ...units.flatMap(({ code, dimension, semantics }) => semantics.map((kind): UnitChoice => ({ value: { kind, unit: code }, label: symbolOfUnit(code) || code, hint: `${kind}, ${dimension}` })))];
}

export function withTheChosen(choices: readonly UnitChoice[], chosen: VariableSemantics | undefined): { readonly choices: readonly UnitChoice[]; readonly chosen: VariableSemantics | undefined } {
  if (chosen === undefined || chosen.kind === 'unspecified') return { choices, chosen: undefined };
  const known = choices.find(({ value }) => value?.kind === chosen.kind && value.unit === chosen.unit);
  return known === undefined ? { choices: [...choices, { value: chosen, label: symbolOfUnit(chosen.unit) || chosen.unit, hint: chosen.kind }], chosen } : { choices, chosen: known.value };
}
