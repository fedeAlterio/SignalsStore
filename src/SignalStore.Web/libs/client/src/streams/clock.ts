export interface Clock {
  callAfter(milliseconds: number, callback: () => void): () => void;
}

export const systemClock: Clock = {
  callAfter: (milliseconds, callback) => {
    const timer = setTimeout(callback, milliseconds);
    return () => clearTimeout(timer);
  },
};

export function waitOrAbort(clock: Clock, milliseconds: number, signal: AbortSignal): Promise<void> {
  return new Promise((resolve) => {
    if (signal.aborted) return resolve();
    const finish = () => {
      cancelTheTimer();
      signal.removeEventListener('abort', finish);
      resolve();
    };
    const cancelTheTimer = clock.callAfter(milliseconds, finish);
    signal.addEventListener('abort', finish);
  });
}
