import { waitOrAbort } from './clock.js';
import { LostConnectionError, readUntilTheConnectionIsLost, type OpenEventStream } from './event-stream-connection.js';
import type { EventStreamSettings } from './event-stream-settings.js';
import type { ServerSentEvent } from './server-sent-events.js';

const keepAliveEvent = 'keepAlive';

export interface StreamOptions {
  readonly signal?: AbortSignal;
  readonly onConnectionLost?: (cause: Error) => void;
}

export async function* followEvents(open: OpenEventStream, settings: EventStreamSettings, options: StreamOptions): AsyncGenerator<ServerSentEvent, void> {
  const { shortestWait, longestWait } = settings.reconnection;
  const signal = options.signal ?? new AbortController().signal;
  let wait = shortestWait;
  while (!signal.aborted) {
    try {
      for await (const event of readUntilTheConnectionIsLost(open, settings, signal)) {
        wait = shortestWait;
        if (event.type !== keepAliveEvent) yield event;
        if (signal.aborted) return;
      }
    } catch (error) {
      if (signal.aborted) return;
      if (!(error instanceof LostConnectionError)) throw error;
      options.onConnectionLost?.(error.cause);
    }

    await waitOrAbort(settings.clock, wait, signal);
    wait = Math.min(wait * 2, longestWait);
  }
}
