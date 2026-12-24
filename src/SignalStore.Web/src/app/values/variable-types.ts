import type { Variable, VariableKind, VariableType, VariableTypeName } from '@signalstore/client';
import { symbolOfUnit } from './symbol-of-unit';

export const labelOfKind: Readonly<Record<VariableKind, string>> = { plain: 'Plain', computed: 'Computed', effect: 'Effect', cronJob: 'Cron' };

export const labelOfType: Readonly<Record<VariableTypeName, string>> = {
  integer: 'Integer',
  float: 'Float',
  boolean: 'Boolean',
  string: 'String',
  rangedFloat: 'Ranged float',
  stringUnion: 'String union',
  color: 'Color',
  dateTime: 'Date and time',
  timeSpan: 'Duration',
  json: 'JSON',
  array: 'Array',
  vector3D: 'Vector 3D',
  quaternion: 'Quaternion',
  matrix3: 'Matrix 3×3',
  matrix4: 'Matrix 4×4',
  effectRuns: 'Effect runs',
  cronJobFirings: 'Cron firings',
};

export type SimpleVariableTypeName = Exclude<VariableTypeName, 'rangedFloat' | 'stringUnion' | 'array'>;

const namesWrittenOnlyByTheEngine: readonly VariableTypeName[] = ['effectRuns', 'cronJobFirings'];
const namesOfTypesWithTheirOwnSettings: readonly VariableTypeName[] = ['rangedFloat', 'stringUnion', 'array'];
const namesOfNumbers: readonly VariableTypeName[] = ['integer', 'float', 'rangedFloat'];

export const namesOfPlainTypes = (Object.keys(labelOfType) as VariableTypeName[]).filter((name) => !namesWrittenOnlyByTheEngine.includes(name));
export const namesOfSimpleTypes = namesOfPlainTypes.filter(isTheNameOfASimpleType);

export function isTheNameOfANumber(name: VariableTypeName): boolean {
  return namesOfNumbers.includes(name);
}

export function isTheNameOfASimpleType(name: VariableTypeName): name is SimpleVariableTypeName {
  return !namesOfTypesWithTheirOwnSettings.includes(name);
}

export function describeType(type: VariableType): string {
  switch (type.kind) {
    case 'array':
      return `Array of ${describeType(type.elementType).toLowerCase()}`;
    case 'rangedFloat':
      return `${labelOfType[type.kind]}, ${type.min} to ${type.max}`;
    case 'stringUnion':
      return `One of ${type.allowedValues.join(', ')}`;
    default:
      return labelOfType[type.kind];
  }
}

export function declaredTypeOf({ definition }: Variable): VariableType | undefined {
  switch (definition.kind) {
    case 'plain':
      return definition.type;
    case 'computed':
      return definition.script.kind === 'inline' ? definition.script.type : undefined;
    case 'effect':
      return { kind: 'effectRuns' };
    case 'cronJob':
      return { kind: 'cronJobFirings' };
  }
}

export function unitOf({ definition }: Variable): string | undefined {
  const semantics = 'semantics' in definition ? definition.semantics : undefined;
  return semantics && 'unit' in semantics ? symbolOfUnit(semantics.unit) : undefined;
}
