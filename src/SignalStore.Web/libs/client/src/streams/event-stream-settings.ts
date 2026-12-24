import type { Clock } from './clock.js';

export interface ReconnectionTimes {
  readonly longestSilence: number;
  readonly shortestWait: number;
  readonly longestWait: number;
}

export const defaultReconnectionTimes: ReconnectionTimes = { longestSilence: 60_000, shortestWait: 1_000, longestWait: 30_000 };

export interface EventStreamSettings {
  readonly clock: Clock;
  readonly reconnection: ReconnectionTimes;
}
