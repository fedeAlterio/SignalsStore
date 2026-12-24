import type { VariableKind } from './definitions.js';
import type { Namespace } from './tree.js';
import type { JsonValue, VariableType } from './values.js';
import type { FoundNamespaces, Variable } from './variables.js';

export interface LiveValue {
  readonly path: string;
  readonly value: JsonValue;
  readonly changedAt: string;
  readonly error?: string;
}

export type LiveValuesEvent =
  | { readonly kind: 'full'; readonly variables: readonly LiveValue[] }
  | { readonly kind: 'changed'; readonly variables: readonly LiveValue[]; readonly removed: readonly string[] };

export type LiveVariablesPageEvent =
  | { readonly kind: 'total'; readonly total: number }
  | ({ readonly kind: 'namespaces' } & FoundNamespaces)
  | { readonly kind: 'page'; readonly variables: readonly Variable[] }
  | { readonly kind: 'changed'; readonly variables: readonly LiveValue[]; readonly redefined: readonly Variable[]; readonly removed: readonly string[] };

export interface LiveTreeChildren {
  readonly namespaces: readonly Namespace[];
  readonly variables: readonly { readonly path: string; readonly kind: VariableKind; readonly type: VariableType }[];
}

export interface FollowedTreeNodes {
  readonly includesTheRoot: boolean;
  readonly namespaces: readonly string[];
}

export type LiveTreeNodesEvent =
  | ({ readonly kind: 'children'; readonly namespace?: string } & LiveTreeChildren)
  | { readonly kind: 'missing'; readonly namespace: string };
