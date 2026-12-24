export type JsonValue = string | number | boolean | null | readonly JsonValue[] | { readonly [name: string]: JsonValue };

export type VariableType =
  | { readonly kind: 'integer' | 'float' | 'boolean' | 'string' | 'color' | 'vector3D' | 'dateTime' | 'timeSpan' | 'json' | 'quaternion' | 'matrix3' | 'matrix4' | 'effectRuns' | 'cronJobFirings' }
  | { readonly kind: 'rangedFloat'; readonly min: number; readonly max: number }
  | { readonly kind: 'stringUnion'; readonly allowedValues: readonly string[] }
  | { readonly kind: 'array'; readonly elementType: VariableType };

export type VariableTypeName = VariableType['kind'];

export type VariableSemantics = { readonly kind: 'unspecified' } | { readonly kind: 'gauge' | 'counter' | 'rate'; readonly unit: string };

export interface ValueWrite {
  readonly path: string;
  readonly value: JsonValue;
  readonly measuredAt?: string;
  readonly createAs?: VariableType;
}

export type WriteOutcome =
  | { readonly kind: 'written' | 'ignoredAsOlder'; readonly path: string }
  | { readonly kind: 'rejected'; readonly path: string; readonly reason: string };
