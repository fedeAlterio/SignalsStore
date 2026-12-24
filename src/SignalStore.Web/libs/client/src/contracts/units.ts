export interface MeasurementUnit {
  readonly code: string;
  readonly dimension: string;
  readonly semantics: readonly ('gauge' | 'counter' | 'rate')[];
}
