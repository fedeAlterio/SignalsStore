import type { Variable } from '@signalstore/client';
import { numberFoundIn, numberOfPages, pageNotReceivedYet, withThePageEvent } from './page-of-variables';

const variable = (path: string, changes: Partial<Variable> = {}): Variable => ({
  path, value: 1, valueChangedAt: 'before', definition: { kind: 'plain', type: { kind: 'float' } }, reads: [], writes: [], description: '', tags: [], createdAt: 'before', definitionChangedAt: 'before', ...changes,
});
const received = withThePageEvent(withThePageEvent(pageNotReceivedYet, { kind: 'total', total: 3 }), { kind: 'page', variables: [variable('a', { error: 'It failed.' }), variable('b'), variable('c')] });

describe('a live page', () => {
  it('applies new values, new definitions and removals', () => {
    const changed = withThePageEvent(received, {
      kind: 'changed',
      variables: [{ path: 'a', value: 2, changedAt: 'now' }],
      redefined: [variable('b', { description: 'New' })],
      removed: ['c'],
    });

    expect(changed.total).toBe(3);
    expect(changed.variables?.map(({ path, value, valueChangedAt, description }) => [path, value, valueChangedAt, description])).toEqual([['a', 2, 'now', ''], ['b', 1, 'before', 'New']]);
  });

  it('counts and pages the namespaces next to the variables', () => {
    const page = withThePageEvent(received, { kind: 'namespaces', total: 120, namespaces: [{ path: 'home', description: '', runsOnItsOwnGrain: true }] });

    expect(page.namespaces?.namespaces.map(({ path }) => path)).toEqual(['home']);
    expect(numberFoundIn(page)).toBe(123);
    expect(numberOfPages(page, 50)).toBe(3);
  });

  it('does not know how many pages there are before both totals arrive', () => {
    const namespacesOnly = withThePageEvent(pageNotReceivedYet, { kind: 'namespaces', total: 120, namespaces: [] });

    expect(numberOfPages(received, 50)).toBeUndefined();
    expect(numberFoundIn(received)).toBeUndefined();
    expect(numberOfPages(namespacesOnly, 50)).toBeUndefined();
  });

  it('forgets the error of a script that works again', () => {
    const changed = withThePageEvent(received, { kind: 'changed', variables: [{ path: 'a', value: 2, changedAt: 'now' }], redefined: [], removed: [] });

    expect(changed.variables?.[0]).not.toHaveProperty('error');
  });
});
