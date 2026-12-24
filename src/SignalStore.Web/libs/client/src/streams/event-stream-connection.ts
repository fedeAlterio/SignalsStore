import { readTheRejection } from '../requests/signal-store-request-error.js';
import type { EventStreamSettings } from './event-stream-settings.js';
import { ServerSentEventParser, type ServerSentEvent } from './server-sent-events.js';

const eventStream = 'text/event-stream';
const statusesThatMayChange: readonly number[] = [408, 429];

export type OpenEventStream = (signal: AbortSignal) => Promise<Response>;

export class LostConnectionError extends Error {
  constructor(override readonly cause: Error) {
    super(cause.message);
    this.name = 'LostConnectionError';
  }
}

export async function* readUntilTheConnectionIsLost(open: OpenEventStream, settings: EventStreamSettings, signal: AbortSignal): AsyncGenerator<ServerSentEvent, never> {
  const connection = new AbortController();
  const close = () => connection.abort();
  signal.addEventListener('abort', close);
  try {
    const response = await receive(settings, connection, () => open(connection.signal));
    const reader = (await bodyOrThrowTheRefusal(response, settings, connection)).getReader();
    const parser = new ServerSentEventParser();
    while (true) {
      const { done, value } = await receive(settings, connection, () => reader.read());
      if (done) throw new LostConnectionError(new Error('The server closed the stream.'));
      yield* parser.read(value);
    }
  } finally {
    signal.removeEventListener('abort', close);
    close();
  }
}

async function bodyOrThrowTheRefusal(response: Response, settings: EventStreamSettings, connection: AbortController): Promise<ReadableStream<Uint8Array>> {
  if (!response.ok) {
    const rejection = await receive(settings, connection, () => readTheRejection(response));
    throw mayAnswerLater(response.status) ? new LostConnectionError(rejection) : rejection;
  }

  const contentType = response.headers.get('content-type');
  if (response.body === null || !contentType?.startsWith(eventStream)) throw new Error(`The server answered ${contentType ?? 'nothing'} instead of ${eventStream}: check the address.`);
  return response.body;
}

async function receive<T>({ clock, reconnection }: EventStreamSettings, connection: AbortController, ask: () => Promise<T>): Promise<T> {
  const stopListeningToTheSilence = clock.callAfter(reconnection.longestSilence, () =>
    connection.abort(new Error(`The server was silent for ${reconnection.longestSilence / 1_000} seconds.`)),
  );
  try {
    return await ask();
  } catch (error) {
    throw new LostConnectionError(error instanceof Error ? error : new Error(String(error)));
  } finally {
    stopListeningToTheSilence();
  }
}

function mayAnswerLater(status: number): boolean {
  return status >= 500 || statusesThatMayChange.includes(status);
}
