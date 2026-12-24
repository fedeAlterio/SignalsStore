import type { VariableDefinition, VariableKind } from './definitions.js';
import type { JsonValue, VariableTypeName } from './values.js';

export interface Variable {
  readonly path: string;
  readonly value: JsonValue;
  readonly valueChangedAt: string;
  readonly definition: VariableDefinition;
  readonly reads: readonly string[];
  readonly writes: readonly string[];
  readonly description: string;
  readonly tags: readonly string[];
  readonly createdAt: string;
  readonly definitionChangedAt: string;
  readonly createdByEffect?: string;
  readonly error?: string;
}

export interface NewVariable {
  readonly path: string;
  readonly definition: VariableDefinition;
  readonly description?: string;
  readonly tags?: readonly string[];
}

export type VariableConflictPolicy = 'fail' | 'skip' | 'overwrite';

export interface AddedVariables {
  readonly added: readonly string[];
  readonly replaced: readonly string[];
  readonly skipped: readonly string[];
}

export interface VariableMetadata {
  readonly path: string;
  readonly description: string;
  readonly tags: readonly string[];
}

export interface VariablesPageQuery {
  readonly text?: string;
  readonly kinds?: readonly VariableKind[];
  readonly types?: readonly VariableTypeName[];
  readonly tags?: readonly string[];
  readonly order?: 'createdAt' | 'path';
  readonly skip?: number;
  readonly take?: number;
}

export interface VariablesPage {
  readonly total: number;
  readonly variables: readonly Variable[];
  readonly namespaces: FoundNamespaces;
}

export interface FoundNamespaces {
  readonly total: number;
  readonly namespaces: readonly FoundNamespace[];
}

export interface FoundNamespace {
  readonly path: string;
  readonly description: string;
  readonly runsOnItsOwnGrain: boolean;
}
