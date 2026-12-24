import type { JsonValue, VariableType } from '@signalstore/client';
import { draftOf, readDraft, startDraftOf } from './value-draft';
import { textOfInstant, textOfValue } from './value-text';
import { namesOfPlainTypes } from './variable-types';

const float: VariableType = { kind: 'float' };

describe('the text of a value', () => {
  it.each<[JsonValue, VariableType | undefined, string]>([
    [0.1 + 0.2, float, '0.3'],
    [true, { kind: 'boolean' }, 'true'],
    ['idle', { kind: 'string' }, 'idle'],
    [{ x: 1, y: 2.5, z: 0 }, { kind: 'vector3D' }, '1, 2.5, 0'],
    [{ status: 'open' }, { kind: 'json' }, '{"status":"open"}'],
    [{ runCount: 0, lastRunAt: null }, { kind: 'effectRuns' }, 'Never ran'],
    [{ firedAt: null }, { kind: 'cronJobFirings' }, 'Never fired'],
    [21.5, undefined, '21.5'],
    [6.99000000000001, float, '6.99'],
    [0.30000000000000004, float, '0.3'],
    [0.0000000123456, float, '1.23456e-8'],
    [1766400000123, float, '1766400000123'],
    [1766400000123.5, float, '1766400000123.5'],
  ])('%j of %j is %s', (value, type, text) => {
    expect(textOfValue(value, type)).toBe(text);
  });

  it('counts the runs of an effect', () => {
    expect(textOfValue({ lastRunAt: '2026-01-01T00:00:00Z', runCount: 1 }, { kind: 'effectRuns' })).toMatch(/^1 run, last /);
  });

  it('of an instant is short, in the time of the reader', () => {
    expect(textOfInstant(new Date(2027, 0, 5, 8, 3, 9).toISOString())).toBe('2027-01-05 08:03:09');
    expect(textOfInstant('soon')).toBe('soon');
  });

  it('is cut when it is very long', () => {
    expect(textOfValue('a'.repeat(10_000), { kind: 'string' })).toHaveLength(301);
  });
});

describe('a written value', () => {
  it.each<[string, VariableType, JsonValue]>([
    [' 12 ', { kind: 'integer' }, 12],
    ['-1.5e2', float, -150],
    [' spaces stay ', { kind: 'string' }, ' spaces stay '],
    ['true', { kind: 'boolean' }, true],
    ['#62b6ff', { kind: 'color' }, '#62b6ff'],
    ['2027-01-31T08:30:00Z', { kind: 'dateTime' }, '2027-01-31T08:30:00Z'],
    ['2027-01-31T08:30:00.1234567+02:00', { kind: 'dateTime' }, '2027-01-31T08:30:00.1234567+02:00'],
    ['{"id": 9007199254740991, "code": "9007199254740993", "size": 1e30}', { kind: 'json' }, { id: 9007199254740991, code: '9007199254740993', size: 1e30 }],
    ['1.12:00:00', { kind: 'timeSpan' }, '1.12:00:00'],
    ['[1, 2]', { kind: 'array', elementType: float }, [1, 2]],
    ['null', { kind: 'json' }, null],
  ])('%j as %j is read', (draft, type, value) => {
    expect(readDraft(draft, type)).toEqual({ kind: 'value', value });
  });

  it.each<[string, VariableType]>([
    ['', float],
    ['1,5', float],
    ['1.5', { kind: 'integer' }],
    ['11', { kind: 'rangedFloat', min: 0, max: 10 }],
    ['other', { kind: 'stringUnion', allowedValues: ['one'] }],
    ['red', { kind: 'color' }],
    ['tomorrow', { kind: 'dateTime' }],
    ['5', { kind: 'dateTime' }],
    ['10/12/2026', { kind: 'dateTime' }],
    ['2027-01-31T08:30:00', { kind: 'dateTime' }],
    ['2027-13-31T08:30:00Z', { kind: 'dateTime' }],
    ['{"id": 9007199254740993}', { kind: 'json' }],
    ['[-9007199254740993]', { kind: 'json' }],
    ['5 minutes', { kind: 'timeSpan' }],
    ['{', { kind: 'json' }],
  ])('%j as %j is a problem', (draft, type) => {
    expect(readDraft(draft, type).kind).toBe('problem');
  });

  it('starts from a valid draft for every type', () => {
    const typeNamed: Partial<Record<VariableType['kind'], VariableType>> = {
      rangedFloat: { kind: 'rangedFloat', min: 2, max: 3 },
      stringUnion: { kind: 'stringUnion', allowedValues: ['one'] },
      array: { kind: 'array', elementType: float },
    };
    const types = namesOfPlainTypes.map((kind) => typeNamed[kind] ?? ({ kind } as VariableType));

    expect(types.filter((type) => readDraft(startDraftOf(type), type).kind === 'problem')).toEqual([]);
  });

  it('comes back the same from the draft of a value', () => {
    expect(readDraft(draftOf({ a: [1, null] }), { kind: 'json' })).toEqual({ kind: 'value', value: { a: [1, null] } });
  });
});
