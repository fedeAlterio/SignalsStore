import type { VariableTypeName } from '@signalstore/client';
import { labelOfType } from './variable-types';

export interface TypeFamily<TName extends VariableTypeName = VariableTypeName> {
  readonly label: string;
  readonly types: readonly TName[];
}

const mostNamesInADescription = 2;

export const familiesOfPlainTypes: readonly TypeFamily[] = [
  { label: 'Numeric', types: ['integer', 'float', 'rangedFloat'] },
  { label: 'Boolean', types: ['boolean'] },
  { label: 'Text', types: ['string'] },
  { label: 'Enum', types: ['stringUnion'] },
  { label: 'Time', types: ['dateTime', 'timeSpan'] },
  { label: 'Color', types: ['color'] },
  { label: 'Spatial', types: ['vector3D', 'quaternion', 'matrix3', 'matrix4'] },
  { label: 'Structured', types: ['json', 'array'] },
];

export function familiesWithOnly<TName extends VariableTypeName>(names: readonly TName[]): readonly TypeFamily<TName>[] {
  return familiesOfPlainTypes.map(({ label, types }) => ({ label, types: names.filter((name) => types.includes(name)) })).filter(({ types }) => types.length > 0);
}

export function isWholeFamilyChosen(family: TypeFamily, chosen: readonly VariableTypeName[]): boolean {
  return family.types.every((type) => chosen.includes(type));
}

export function withTheFamilyToggled(family: TypeFamily, chosen: readonly VariableTypeName[]): readonly VariableTypeName[] {
  const others = chosen.filter((type) => !family.types.includes(type));
  return isWholeFamilyChosen(family, chosen) ? others : [...others, ...family.types];
}

export function describeChosenTypes(chosen: readonly VariableTypeName[]): string {
  if (chosen.length === 0) return 'All types';
  const names = familiesOfPlainTypes.flatMap((family) => (isWholeFamilyChosen(family, chosen) ? [family.label] : family.types.filter((type) => chosen.includes(type)).map((type) => labelOfType[type])));
  return names.length > mostNamesInADescription ? `${chosen.length} types` : names.join(', ');
}
