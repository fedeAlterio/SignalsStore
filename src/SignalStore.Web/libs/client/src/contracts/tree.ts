import type { Variable } from './variables.js';

export type GrainOfANamespace = 'ofTheNamespaceAbove' | 'itsOwn' | 'itsOwnAskedByTheNamespaceAbove';

export interface Namespace {
  readonly path: string;
  readonly description: string;
  readonly grain: GrainOfANamespace;
  readonly createdByEffect?: string;
}

export interface NewNamespace {
  readonly path: string;
  readonly description?: string;
}

export interface TreeChildren {
  readonly namespaces: readonly Namespace[];
  readonly variables: readonly Variable[];
}
