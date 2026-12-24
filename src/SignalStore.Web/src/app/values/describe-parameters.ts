import type { FunctionParameter } from '@signalstore/client';
import { describeType } from './variable-types';

export function describeParameters(parameters: readonly FunctionParameter[]): string {
  return parameters.map(({ name, type }) => `${name}: ${describeType(type)}`).join(', ');
}
