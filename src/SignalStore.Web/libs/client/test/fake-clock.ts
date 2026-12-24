import type { Clock } from '../src/streams/clock.js';
import { defaultReconnectionTimes } from '../src/streams/event-stream-settings.js';

const { longestSilence } = defaultReconnectionTimes;

interface Timer {
  readonly milliseconds: number;
  readonly callback: () => void;
}

export class FakeClock implements Clock {
  private readonly timers = new Set<Timer>();

  callAfter(milliseconds: number, callback: () => void): () => void {
    const timer = { milliseconds, callback };
    this.timers.add(timer);
    return () => this.timers.delete(timer);
  }

  async letTheNextWaitPass(): Promise<number> {
    const wait = await this.next((timer) => timer.milliseconds !== longestSilence);
    this.fire(wait);
    return wait.milliseconds;
  }

  async letTheSilencePass(): Promise<void> {
    this.fire(await this.next((timer) => timer.milliseconds === longestSilence));
  }

  get isListeningToTheSilence(): boolean {
    return [...this.timers].some((timer) => timer.milliseconds === longestSilence);
  }

  private async next(isTheOne: (timer: Timer) => boolean): Promise<Timer> {
    while (true) {
      const timer = [...this.timers].find(isTheOne);
      if (timer !== undefined) return timer;
      await everythingPendingRuns();
    }
  }

  private fire(timer: Timer): void {
    this.timers.delete(timer);
    timer.callback();
  }
}

export function everythingPendingRuns(): Promise<void> {
  return new Promise((resolve) => setImmediate(resolve));
}
