import type { NewAction } from '@signalstore/client';
import { problemsOf } from '../definitions/reading';
import { actionDraftOf, readAction } from './action-draft';

const changeSetpoint: NewAction = {
  name: 'changeSetpoint',
  definition: {
    source: 'room1.setpoint = wanted;',
    parameters: [{ name: 'wanted', type: 'float' }],
    guard: { condition: '!room1.doorOpen', rejectionMessage: 'Close the door.' },
    coalescing: 'latestInvocationPerCaller',
  },
};

describe('an action', () => {
  it.each<NewAction>([
    changeSetpoint,
    { ...changeSetpoint, definition: { ...changeSetpoint.definition, guard: { condition: 'true' } } },
    { name: 'resetAlarm', definition: { source: 'room1.alarm = false;', parameters: [], coalescing: 'everyInvocationRuns' } },
  ])('that is opened and saved untouched stays the same: %j', (action) => {
    expect(readAction(actionDraftOf({ ...action, reads: [], writes: [] }))).toEqual({ kind: 'read', result: action });
  });

  it('tells every problem of its fields at once', () => {
    const draft = { ...actionDraftOf(undefined), name: '2nd', runs: 'onlyWhen', parameters: [{ name: 'Wanted', type: 'float' }] } as const;

    expect(Object.keys(problemsOf(readAction(draft)))).toEqual(['name', 'parameters', 'condition', 'source']);
  });

  it('has parameters with different names', () => {
    const parameter = { name: 'wanted', type: 'float' } as const;

    expect(problemsOf(readAction({ ...actionDraftOf({ ...changeSetpoint, reads: [], writes: [] }), parameters: [parameter, parameter] }))).toEqual({ parameters: 'The parameter wanted appears more than once.' });
  });

  it('forgets the condition when it always runs', () => {
    const reading = readAction({ ...actionDraftOf({ ...changeSetpoint, reads: [], writes: [] }), runs: 'always' });

    expect(reading.kind === 'read' && reading.result.definition).not.toHaveProperty('guard');
  });
});
