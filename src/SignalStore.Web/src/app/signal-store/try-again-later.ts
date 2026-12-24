import { SignalStoreRequestError } from '@signalstore/client';
import { EMPTY, retry, timer, type MonoTypeOperatorFunction } from 'rxjs';

const pauseBeforeAnotherAttempt = 3_000;
const statusesThatAnotherAttemptCannotChange: readonly number[] = [400, 401, 403];

export function tryAgainLater<TValue>(tellTheFirstFailure: (error: unknown) => void): MonoTypeOperatorFunction<TValue> {
  return retry({
    resetOnSuccess: true,
    delay: (error: unknown, attempt) => {
      if (attempt === 1) tellTheFirstFailure(error);
      return canBeTriedAgain(error) ? timer(pauseBeforeAnotherAttempt) : EMPTY;
    },
  });
}

function canBeTriedAgain(error: unknown): boolean {
  return !(error instanceof SignalStoreRequestError && statusesThatAnotherAttemptCannotChange.includes(error.status));
}
