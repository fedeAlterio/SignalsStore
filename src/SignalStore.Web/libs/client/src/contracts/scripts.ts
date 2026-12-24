import type { JsonValue, VariableType } from './values.js';

export interface ActionDefinition {
  readonly source: string;
  readonly parameters?: readonly { readonly name: string; readonly type: 'integer' | 'float' | 'boolean' | 'string' | 'json' }[] | null;
  readonly guard?: { readonly condition: string; readonly rejectionMessage?: string };
  readonly coalescing?: 'everyInvocationRuns' | 'latestInvocationPerCaller';
}

export interface NewAction {
  readonly name: string;
  readonly definition: ActionDefinition;
}

export interface Action extends NewAction {
  readonly reads: readonly string[];
  readonly writes: readonly string[];
}

export interface ActionInvocation {
  readonly action: string;
  readonly arguments?: Readonly<Record<string, JsonValue>>;
  readonly caller?: string;
}

export type ActionOutcome =
  | { readonly kind: 'applied'; readonly changed: readonly string[] }
  | { readonly kind: 'rejected' | 'failed'; readonly message: string }
  | { readonly kind: 'notFound' | 'superseded' };

export interface FunctionParameter {
  readonly name: string;
  readonly type: VariableType;
  readonly default?: JsonValue;
}

export type FunctionDefinition =
  | { readonly kind: 'scalar'; readonly parameters: readonly FunctionParameter[]; readonly returnType: VariableType; readonly body: string }
  | {
      readonly kind: 'computedBody';
      readonly parameters: readonly FunctionParameter[];
      readonly resultType: VariableType;
      readonly namespaceVariables: readonly { readonly path: string; readonly type: VariableType }[];
      readonly body: string;
    }
  | {
      readonly kind: 'effectBody';
      readonly parameters: readonly FunctionParameter[];
      readonly namespaceVariables: readonly { readonly path: string; readonly type: VariableType; readonly role: 'trigger' | 'triggerAndWrite' | 'write' | 'read' }[];
      readonly body: string;
    };

export interface SpaceFunction {
  readonly name: string;
  readonly definition: FunctionDefinition;
}

export interface FunctionChange {
  readonly warning?: string;
}
