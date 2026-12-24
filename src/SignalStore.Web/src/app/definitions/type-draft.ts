import type { VariableType, VariableTypeName } from '@signalstore/client';
import { problems, read, type Reading } from './reading';

export interface TypeDraft {
  readonly name: VariableTypeName;
  readonly min: string;
  readonly max: string;
  readonly allowedValues: string;
  readonly element: VariableType;
}

export const newTypeDraft: TypeDraft = { name: 'float', min: '0', max: '100', allowedValues: '', element: { kind: 'float' } };

export function typeDraftOf(type: VariableType | undefined): TypeDraft {
  if (type === undefined) return newTypeDraft;
  switch (type.kind) {
    case 'rangedFloat':
      return { ...newTypeDraft, name: type.kind, min: String(type.min), max: String(type.max) };
    case 'stringUnion':
      return { ...newTypeDraft, name: type.kind, allowedValues: type.allowedValues.join('\n') };
    case 'array':
      return { ...newTypeDraft, name: type.kind, element: type.elementType };
    default:
      return { ...newTypeDraft, name: type.kind };
  }
}

export function readType({ name, min, max, allowedValues, element }: TypeDraft): Reading<VariableType, 'type'> {
  switch (name) {
    case 'rangedFloat':
      return isARange(min, max) ? read({ kind: name, min: Number(min), max: Number(max) }) : problems({ type: 'Write two numbers, the first lower than the second.' });
    case 'stringUnion':
      return readStringUnion(allowedValues);
    case 'array':
      return read({ kind: name, elementType: element });
    default:
      return read({ kind: name });
  }
}

function readStringUnion(allowedValues: string): Reading<VariableType, 'type'> {
  const values = [...new Set(allowedValues.split('\n').map((value) => value.trim()).filter((value) => value !== ''))];
  return values.length === 0 ? problems({ type: 'Write at least one allowed value.' }) : read({ kind: 'stringUnion', allowedValues: values });
}

function isARange(min: string, max: string): boolean {
  return min.trim() !== '' && max.trim() !== '' && Number(min) < Number(max);
}
