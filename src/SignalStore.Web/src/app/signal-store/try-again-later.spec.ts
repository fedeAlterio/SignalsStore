import { SignalStoreRequestError } from '@signalstore/client';
import { defer } from 'rxjs';
import { tryAgainLater } from './try-again-later';

describe('a failed read', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  const readThatFailsWith = (errors: readonly Error[]) => {
    const [left, told, received] = [[...errors], [] as unknown[], [] as string[]];
    const subscription = defer(async () => {
      const error = left.shift();
      if (error !== undefined) throw error;
      return 'read';
    })
      .pipe(tryAgainLater((failure) => told.push(failure)))
      .subscribe((value) => received.push(value));
    return { told, received, subscription };
  };

  it('is tried again until it works, and told once', async () => {
    const failure = new SignalStoreRequestError(502, 'Bad gateway');
    const { told, received } = readThatFailsWith([failure, new TypeError('offline')]);

    await vi.advanceTimersByTimeAsync(6_000);

    expect(received).toEqual(['read']);
    expect(told).toEqual([failure]);
  });

  it.each([400, 401, 403])('is not tried again after a %d', async (status) => {
    const { told, received } = readThatFailsWith([new SignalStoreRequestError(status, 'Refused')]);

    await vi.advanceTimersByTimeAsync(60_000);

    expect(received).toEqual([]);
    expect(told).toHaveLength(1);
  });
});
