import type { LiveValue } from '../contracts/live-events.js';
import type { JsonValue } from '../contracts/values.js';

export type SubscriptionState =
  | { readonly kind: 'connecting' }
  | { readonly kind: 'live' }
  | { readonly kind: 'missing' }
  | { readonly kind: 'reconnecting'; readonly cause: Error }
  | { readonly kind: 'failed'; readonly error: Error };

export interface VariableListener {
  readonly onValue: (value: JsonValue, variable: LiveValue) => void;
  readonly onState: ((state: SubscriptionState) => void) | undefined;
}

export function tellTheState(listener: VariableListener, state: SubscriptionState): void {
  callWithoutStoppingTheOthers(() => listener.onState?.(state));
}

export function tellTheValue(listener: VariableListener, variable: LiveValue): void {
  callWithoutStoppingTheOthers(() => listener.onValue(variable.value, variable));
}

function callWithoutStoppingTheOthers(call: () => void): void {
  try {
    call();
  } catch (error) {
    console.error('A listener of a SignalStore variable failed.', error);
  }
}
