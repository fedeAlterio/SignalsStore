import type { LiveTreeNodesEvent } from '@signalstore/client';
import { emptyTree, followedNamespacesOf, openNamespacesOf, rowsOf, childrenShownAtATime, withMoreChildrenOf, withTheEvent, withTheNamespaceOpen, withTheNamespaceToggled, type TreeState } from './tree-state';

function childrenOf(namespace: string | undefined, namespaces: readonly string[], variables: readonly string[]): LiveTreeNodesEvent {
  return {
    kind: 'children',
    ...(namespace === undefined ? {} : { namespace }),
    namespaces: namespaces.map((path) => ({ path, description: '', grain: 'ofTheNamespaceAbove' })),
    variables: variables.map((path) => ({ path, kind: 'plain', type: { kind: 'float' } })),
  };
}

const shape = (state: TreeState) => rowsOf(state).map((row) => `${'  '.repeat(row.depth)}${row.key}`);
const root = withTheEvent(emptyTree, childrenOf(undefined, ['room1', 'room2'], ['temperature']));

describe('the tree', () => {
  it('shows the namespaces before the variables', () => {
    expect(shape(root)).toEqual(['namespace:room1', 'namespace:room2', 'variable:temperature']);
  });

  it('shows that an open namespace is loading, then its children', () => {
    const open = withTheNamespaceToggled(root, 'room1');
    expect(shape(open)[1]).toBe('  loading:room1');

    expect(shape(withTheEvent(open, childrenOf('room1', [], ['room1.speed']))).slice(0, 2)).toEqual(['namespace:room1', '  variable:room1.speed']);
    expect(shape(withTheEvent(open, childrenOf('room1', [], [])))[1]).toBe('  empty:room1');
  });

  it('follows only the open namespaces that can be seen', () => {
    const nested = withTheEvent(withTheNamespaceOpen(root, 'room1.stove'), childrenOf('room1', ['room1.stove'], []));
    expect(openNamespacesOf(nested)).toEqual(['room1', 'room1.stove']);
    expect(openNamespacesOf(withTheNamespaceToggled(nested, 'room1'))).toEqual([]);
    expect(openNamespacesOf(withTheNamespaceOpen(root, 'nowhere'))).toEqual([]);
  });

  it('forgets a missing namespace and what is under it', () => {
    const nested = withTheEvent(withTheNamespaceOpen(root, 'room1.stove'), childrenOf('room1', ['room1.stove'], []));
    const gone = withTheEvent(nested, { kind: 'missing', namespace: 'room1' });
    expect(gone.expanded.size).toBe(0);
    expect(gone.childrenByNamespace.size).toBe(0);
  });

  it('shows many namespaces a part at a time, before the variables', () => {
    const names = Array.from({ length: 150 }, (_, index) => `n${index}`);
    const many = withTheEvent(emptyTree, childrenOf(undefined, names, ['temperature']));
    expect(rowsOf(many)).toHaveLength(101);
    expect(rowsOf(many).at(-1)).toMatchObject({ kind: 'more', hidden: 51 });
    expect(shape(withMoreChildrenOf(many, undefined)).at(-1)).toBe('variable:temperature');
  });

  it('shows an open namespace even beyond the part shown', () => {
    const paths = Array.from({ length: childrenShownAtATime + 5 }, (_, index) => `n${index}`);
    const state = withTheNamespaceOpen(withTheEvent(emptyTree, childrenOf(undefined, paths, [])), 'n103');

    expect(shape(state).slice(-3)).toEqual(['namespace:n103', '  loading:n103', 'more:undefined']);
    expect(rowsOf(state).at(-1)).toMatchObject({ hidden: 4 });
  });

  it('never follows more namespaces than one stream can', () => {
    const names = Array.from({ length: 250 }, (_, index) => `n${index}`);
    const shown = [0, 1, 2].reduce((state) => withMoreChildrenOf(state, undefined), withTheEvent(emptyTree, childrenOf(undefined, names, [])));
    expect(followedNamespacesOf(names.reduce(withTheNamespaceOpen, shown))).toHaveLength(199);
  });

  it('shows many variables a part at a time', () => {
    const many = withTheEvent(emptyTree, childrenOf(undefined, [], Array.from({ length: 250 }, (_, index) => `v${index}`)));
    expect(rowsOf(many).at(-1)).toMatchObject({ kind: 'more', hidden: 150 });
    expect(rowsOf(many)).toHaveLength(childrenShownAtATime + 1);
    expect(rowsOf(withMoreChildrenOf(withMoreChildrenOf(many, undefined), undefined))).toHaveLength(250);
  });
});
