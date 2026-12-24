import type { LiveTreeNodesEvent, Namespace, VariableKind, VariableType } from '@signalstore/client';

const maximumFollowedNodes = 200;
export const maximumOpenNamespaces = maximumFollowedNodes - 1;
export const childrenShownAtATime = 100;

export interface TreeVariable {
  readonly path: string;
  readonly kind: VariableKind;
  readonly type: VariableType;
}

interface NodeChildren {
  readonly namespaces: readonly Namespace[];
  readonly variables: readonly TreeVariable[];
}

export interface TreeState {
  readonly root: NodeChildren | undefined;
  readonly childrenByNamespace: ReadonlyMap<string, NodeChildren>;
  readonly expanded: ReadonlySet<string>;
  readonly shownChildrenByNode: ReadonlyMap<string | undefined, number>;
}

export type TreeRow =
  | { readonly kind: 'namespace'; readonly key: string; readonly depth: number; readonly namespace: Namespace; readonly isExpanded: boolean }
  | { readonly kind: 'variable'; readonly key: string; readonly depth: number; readonly variable: TreeVariable }
  | { readonly kind: 'more'; readonly key: string; readonly depth: number; readonly node: string | undefined; readonly hidden: number }
  | { readonly kind: 'loading' | 'empty'; readonly key: string; readonly depth: number };

export const emptyTree: TreeState = { root: undefined, childrenByNamespace: new Map(), expanded: new Set(), shownChildrenByNode: new Map() };

export function withTheEvent(state: TreeState, event: LiveTreeNodesEvent): TreeState {
  if (event.kind === 'missing') return withoutTheNamespace(state, event.namespace);
  const children = { namespaces: event.namespaces, variables: event.variables };
  return event.namespace === undefined
    ? { ...state, root: children }
    : { ...state, childrenByNamespace: new Map(state.childrenByNamespace).set(event.namespace, children) };
}

export function withTheNamespaceToggled(state: TreeState, path: string): TreeState {
  return state.expanded.has(path) ? { ...state, expanded: new Set([...state.expanded].filter((open) => open !== path)) } : withTheNamespaceOpen(state, path);
}

export function withTheNamespaceOpen(state: TreeState, path: string): TreeState {
  return { ...state, expanded: new Set([...state.expanded, ...withItsAncestors(path)]) };
}

export function withMoreChildrenOf(state: TreeState, node: string | undefined): TreeState {
  const shown = state.shownChildrenByNode.get(node) ?? childrenShownAtATime;
  return { ...state, shownChildrenByNode: new Map(state.shownChildrenByNode).set(node, shown + childrenShownAtATime) };
}

export function openNamespacesOf(state: TreeState): readonly string[] {
  return openNamespacesUnder(state, undefined, state.root);
}

export function followedNamespacesOf(state: TreeState): readonly string[] {
  return openNamespacesOf(state).slice(0, maximumOpenNamespaces);
}

export function rowsOf(state: TreeState): readonly TreeRow[] {
  return state.root === undefined ? [] : rowsOfTheNode(state, undefined, state.root, 0);
}

function openNamespacesUnder(state: TreeState, node: string | undefined, children: NodeChildren | undefined): readonly string[] {
  return (children === undefined ? [] : shownChildrenOf(state, node, children).namespaces)
    .filter(({ path }) => state.expanded.has(path))
    .flatMap(({ path }) => [path, ...openNamespacesUnder(state, path, state.childrenByNamespace.get(path))]);
}

function shownChildrenOf(state: TreeState, node: string | undefined, { namespaces, variables }: NodeChildren): NodeChildren {
  const shown = state.shownChildrenByNode.get(node) ?? childrenShownAtATime;
  return { namespaces: namespaces.filter(({ path }, index) => index < shown || state.expanded.has(path)), variables: variables.slice(0, Math.max(0, shown - namespaces.length)) };
}

function rowsOfTheNode(state: TreeState, node: string | undefined, children: NodeChildren, depth: number): readonly TreeRow[] {
  const { namespaces, variables } = shownChildrenOf(state, node, children);
  const hidden = children.namespaces.length + children.variables.length - namespaces.length - variables.length;
  return [
    ...namespaces.flatMap((namespace) => rowsOfTheNamespace(state, namespace, depth)),
    ...variables.map((variable): TreeRow => ({ kind: 'variable', key: `variable:${variable.path}`, depth, variable })),
    ...(hidden > 0 ? [{ kind: 'more', key: `more:${node}`, depth, node, hidden } as const] : []),
  ];
}

function rowsOfTheNamespace(state: TreeState, namespace: Namespace, depth: number): readonly TreeRow[] {
  const { path } = namespace;
  const isExpanded = state.expanded.has(path);
  const row: TreeRow = { kind: 'namespace', key: `namespace:${path}`, depth, namespace, isExpanded };
  return isExpanded ? [row, ...rowsUnderTheNamespace(state, path, depth + 1)] : [row];
}

function rowsUnderTheNamespace(state: TreeState, path: string, depth: number): readonly TreeRow[] {
  const children = state.childrenByNamespace.get(path);
  if (children === undefined) return [{ kind: 'loading', key: `loading:${path}`, depth }];
  const rows = rowsOfTheNode(state, path, children, depth);
  return rows.length === 0 ? [{ kind: 'empty', key: `empty:${path}`, depth }] : rows;
}

function withoutTheNamespace(state: TreeState, missing: string): TreeState {
  const isGone = (path: string) => path === missing || path.startsWith(`${missing}.`);
  return {
    ...state,
    childrenByNamespace: new Map([...state.childrenByNamespace].filter(([path]) => !isGone(path))),
    expanded: new Set([...state.expanded].filter((path) => !isGone(path))),
  };
}

function withItsAncestors(path: string): readonly string[] {
  const segments = path.split('.');
  return segments.map((_, index) => segments.slice(0, index + 1).join('.'));
}
