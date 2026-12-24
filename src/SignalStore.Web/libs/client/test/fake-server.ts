import type { Clock } from '../src/streams/clock.js';
import { SignalStoreClient } from '../src/index.js';

export interface ReceivedRequest {
  readonly method: string;
  readonly address: string;
  readonly headers: Headers;
  readonly body: unknown;
  readonly signal: AbortSignal | null;
}

export type Answer = (request: ReceivedRequest) => Response | Promise<Response>;

export class FakeServer {
  readonly requests: ReceivedRequest[] = [];

  constructor(private readonly answer: Answer) {}

  readonly fetch: typeof globalThis.fetch = async (address, init) => {
    const body = typeof init?.body === 'string' ? (JSON.parse(init.body) as unknown) : undefined;
    const request = { method: init?.method ?? 'GET', address: String(address), headers: new Headers(init?.headers), body, signal: init?.signal ?? null };
    this.requests.push(request);
    return this.answer(request);
  };

  clientWith(clock: Clock): SignalStoreClient {
    return new SignalStoreClient({ address: 'http://villa/', accessToken: 'secret', fetch: this.fetch, clock });
  }
}

export class FakeStream {
  private readonly encoder = new TextEncoder();
  private controller: ReadableStreamDefaultController<Uint8Array> | undefined;
  isClosedByTheClient = false;

  readonly answer: Answer = (request) => {
    const body = new ReadableStream<Uint8Array>({ start: (controller) => void (this.controller = controller) });
    request.signal?.addEventListener('abort', () => {
      this.isClosedByTheClient = true;
      this.controller?.error(request.signal?.reason);
    });
    return new Response(body, { headers: { 'content-type': 'text/event-stream' } });
  };

  send(type: string, data: unknown): void {
    this.sendBytes(this.encoder.encode(`event: ${type}\ndata: ${JSON.stringify(data)}\n\n`));
  }

  sendBytes(bytes: Uint8Array): void {
    this.controller?.enqueue(bytes);
  }

  end(): void {
    this.controller?.close();
  }

  break(): void {
    this.controller?.error(new TypeError('The connection was reset.'));
  }
}

export function answerInOrder(...answers: Answer[]): Answer {
  return (request) => {
    const answer = answers.shift();
    if (answer === undefined) throw new Error(`No answer is left for ${request.address}.`);
    return answer(request);
  };
}

export const refuse = (status: number, detail?: string): Answer => () =>
  new Response(detail === undefined ? null : JSON.stringify({ detail }), { status, headers: detail === undefined ? {} : { 'content-type': 'application/problem+json' } });

export const beUnreachable: Answer = () => {
  throw new TypeError('fetch failed');
};
