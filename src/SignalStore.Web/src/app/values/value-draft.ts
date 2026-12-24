import type { JsonValue, VariableType } from '@signalstore/client';

export type ReadDraft = { readonly kind: 'value'; readonly value: JsonValue } | { readonly kind: 'problem'; readonly problem: string };

const integer = /^[+-]?\d+$/;
const color = /^#([0-9a-f]{6}|[0-9a-f]{8})$/i;
const instantWithItsZone = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(:\d{2}(\.\d{1,7})?)?(Z|[+-]\d{2}:\d{2})$/;
const textInJson = /"(?:[^"\\]|\\.)*"/g;
const integerInJson = /(?<![\d.eE+])-?\d+(?![\d.eE])/g;
const duration = /^-?(\d+\.)?\d{1,2}:\d{2}(:\d{2}(\.\d{1,7})?)?$/;

const startDrafts: Partial<Readonly<Record<VariableType['kind'], string>>> = {
  integer: '0',
  float: '0',
  boolean: 'false',
  color: '#62B6FF',
  timeSpan: '00:00:00',
  json: '{}',
  array: '[]',
  vector3D: '{ "x": 0, "y": 0, "z": 0 }',
  quaternion: '{ "x": 0, "y": 0, "z": 0, "w": 1 }',
  matrix3: '[1, 0, 0, 0, 1, 0, 0, 0, 1]',
  matrix4: '[1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]',
};

export function startDraftOf(type: VariableType): string {
  switch (type.kind) {
    case 'rangedFloat':
      return String(type.min);
    case 'stringUnion':
      return type.allowedValues[0] ?? '';
    case 'dateTime':
      return new Date().toISOString();
    default:
      return startDrafts[type.kind] ?? '';
  }
}

export function draftOf(value: JsonValue): string {
  return typeof value === 'object' ? JSON.stringify(value, null, 2) : String(value);
}

export function readDraft(draft: string, type: VariableType): ReadDraft {
  const text = draft.trim();
  switch (type.kind) {
    case 'string':
      return valueOf(draft);
    case 'integer':
      return integer.test(text) ? valueOf(Number(text)) : problemOf('Write a whole number.');
    case 'float':
      return isNumeric(text) ? valueOf(Number(text)) : problemOf('Write a number, with a point for the decimals.');
    case 'rangedFloat':
      return isNumeric(text) && Number(text) >= type.min && Number(text) <= type.max ? valueOf(Number(text)) : problemOf(`Write a number from ${type.min} to ${type.max}.`);
    case 'boolean':
      return text === 'true' || text === 'false' ? valueOf(text === 'true') : problemOf('Choose true or false.');
    case 'stringUnion':
      return type.allowedValues.includes(draft) ? valueOf(draft) : problemOf('Choose one of the allowed values.');
    case 'color':
      return color.test(text) ? valueOf(text) : problemOf('Write a color such as #62B6FF.');
    case 'dateTime':
      return instantWithItsZone.test(text) && !Number.isNaN(Date.parse(text)) ? valueOf(text) : problemOf('Write a date and time with its zone, such as 2027-01-31T08:30:00Z.');
    case 'timeSpan':
      return duration.test(text) ? valueOf(text) : problemOf('Write a duration such as 00:05:00, or 1.12:00:00 for a day and a half.');
    default:
      return readJson(text);
  }
}

export function readJson(text: string): ReadDraft {
  try {
    const value = JSON.parse(text) as JsonValue;
    const inexact = integersThatWouldChange(text)[0];
    return inexact === undefined ? valueOf(value) : problemOf(`The number ${inexact} is too large to be kept exactly here: write it as a text, or change this value through the API.`);
  } catch (error) {
    return problemOf(`This is not valid JSON: ${error instanceof Error ? error.message : String(error)}`);
  }
}

function integersThatWouldChange(json: string): readonly string[] {
  return (json.replace(textInJson, '""').match(integerInJson) ?? []).filter((integer) => !Number.isSafeInteger(Number(integer)));
}

function isNumeric(text: string): boolean {
  return text !== '' && Number.isFinite(Number(text));
}

function valueOf(value: JsonValue): ReadDraft {
  return { kind: 'value', value };
}

function problemOf(problem: string): ReadDraft {
  return { kind: 'problem', problem };
}
