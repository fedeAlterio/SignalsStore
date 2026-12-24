import type { JsonValue, VariableSemantics, VariableType } from './values.js';

export type ScriptOfAFunction = { readonly kind: 'function'; readonly name: string; readonly arguments: readonly JsonValue[] };

export type ComputedScript =
  | { readonly kind: 'inline'; readonly type: VariableType; readonly source: string }
  | ScriptOfAFunction;

export type EffectScript =
  | { readonly kind: 'inline'; readonly source: string; readonly dependsOn: readonly string[] }
  | ScriptOfAFunction;

export type EffectPacing =
  | { readonly kind: 'none' }
  | { readonly kind: 'throttled'; readonly window: string; readonly edges: 'leading' | 'trailing' | 'leadingAndTrailing' }
  | { readonly kind: 'debounced'; readonly window: string };

export type VariableDefinition =
  | { readonly kind: 'plain'; readonly type: VariableType; readonly semantics?: VariableSemantics | null; readonly startValue?: JsonValue }
  | { readonly kind: 'computed'; readonly script: ComputedScript; readonly semantics?: VariableSemantics | null }
  | { readonly kind: 'effect'; readonly script: EffectScript; readonly start?: 'immediate' | 'atTheFirstChange'; readonly pacing?: EffectPacing | null }
  | { readonly kind: 'cronJob'; readonly expression: string; readonly recovery?: 'skipMissed' | 'fireLatestMissed' };

export type VariableKind = VariableDefinition['kind'];
