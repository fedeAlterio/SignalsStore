import type { VariableTypeName } from '@signalstore/client';

export const colorOfType: Readonly<Record<VariableTypeName, string>> = {
  integer: 'var(--type-number)',
  float: 'var(--type-number)',
  rangedFloat: 'var(--type-number)',
  boolean: 'var(--type-boolean)',
  string: 'var(--type-text)',
  stringUnion: 'var(--type-union)',
  color: 'var(--type-color)',
  dateTime: 'var(--type-time)',
  timeSpan: 'var(--type-time)',
  cronJobFirings: 'var(--type-time)',
  vector3D: 'var(--type-spatial)',
  quaternion: 'var(--type-spatial)',
  matrix3: 'var(--type-spatial)',
  matrix4: 'var(--type-spatial)',
  json: 'var(--type-structured)',
  array: 'var(--type-structured)',
  effectRuns: 'var(--type-boolean)',
};
