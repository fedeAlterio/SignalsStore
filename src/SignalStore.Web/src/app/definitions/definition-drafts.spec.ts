import type { VariableDefinition } from '@signalstore/client';
import { computedDraftOf, cronJobDraftOf, effectDraftOf, newPlainDraft, readComputed, readCronJob, readEffect, readPlain, type DefinitionReading } from './definition-drafts';
import { problemsOf } from './reading';
import { typeDraftOf } from './type-draft';

const readAgain = (definition: Exclude<VariableDefinition, { kind: 'plain' }>): DefinitionReading => {
  switch (definition.kind) {
    case 'computed':
      return readComputed(computedDraftOf(definition));
    case 'effect':
      return readEffect(effectDraftOf(definition));
    case 'cronJob':
      return readCronJob(cronJobDraftOf(definition));
  }
};

describe('a definition', () => {
  it.each<Exclude<VariableDefinition, { kind: 'plain' }>>([
    { kind: 'computed', script: { kind: 'inline', type: { kind: 'float' }, source: 'room1.a * 2' }, semantics: { kind: 'counter', unit: 'kWh' } },
    { kind: 'computed', script: { kind: 'inline', type: { kind: 'float' }, source: '1' }, semantics: { kind: 'unspecified' } },
    { kind: 'computed', script: { kind: 'function', name: 'isHot', arguments: [80, null] } },
    { kind: 'effect', script: { kind: 'inline', source: 'room1.b = 1;', dependsOn: ['room1.a'] }, start: 'atTheFirstChange', pacing: { kind: 'throttled', window: '00:00:05', edges: 'trailing' } },
    { kind: 'effect', script: { kind: 'function', name: 'watch', arguments: [] }, start: 'immediate', pacing: { kind: 'debounced', window: '00:00:01' } },
    { kind: 'cronJob', expression: '*/5 * * * *', recovery: 'fireLatestMissed' },
  ])('that is opened and saved untouched stays the same: %j', (definition) => {
    expect(readAgain(definition)).toEqual({ kind: 'read', result: definition });
  });

  it('has no unit when its type is not a number', () => {
    expect(readPlain({ type: typeDraftOf({ kind: 'string' }), semantics: { kind: 'gauge', unit: 'Cel' }, startValue: '' })).toEqual({ kind: 'read', result: { kind: 'plain', type: { kind: 'string' }, startValue: '' } });
  });

  it('tells every problem of its fields at once', () => {
    const script = { from: 'inline', source: ' ', functionName: undefined, functionArguments: '{}' } as const;

    expect(Object.keys(problemsOf(readEffect({ ...effectDraftOf(undefined), script, pacing: 'debounced', window: 'soon' })))).toEqual(['source', 'dependsOn', 'window']);
    expect(Object.keys(problemsOf(readComputed({ ...computedDraftOf(undefined), script: { ...script, from: 'function' } })))).toEqual(['function', 'arguments']);
    expect(problemsOf(readPlain({ ...newPlainDraft, startValue: 'x' }))).toHaveProperty('startValue');
    expect(problemsOf(readPlain({ ...newPlainDraft, type: { ...typeDraftOf(undefined), name: 'stringUnion' } }))).toHaveProperty('type');
    expect(problemsOf(readCronJob({ expression: '', recovery: 'skipMissed' }))).toHaveProperty('expression');
  });
});
