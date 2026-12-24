import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { LiveValuesEvent } from '../src/index.js';
import { SignalStoreClient, SignalStoreRequestError } from '../src/index.js';
import { everythingPendingRuns, FakeClock } from './fake-clock.js';
import { answerInOrder, beUnreachable, FakeServer, FakeStream, refuse, type Answer } from './fake-server.js';

const full = (value: unknown) => ({ variables: [{ path: 'room1.temperature', value, changedAt: '2026-01-01T00:00:00Z' }] });

function follow(clock: FakeClock, answers: Answer[], signal?: AbortSignal) {
  const server = new FakeServer(answerInOrder(...answers));
  const events = server.clientWith(clock).space('villa').streamValues(['room1.temperature'], signal === undefined ? {} : { signal })[Symbol.asyncIterator]();
  return { server, events };
}

async function nextValue(events: AsyncIterator<LiveValuesEvent>): Promise<unknown> {
  const { value } = await events.next();
  return (value as LiveValuesEvent).variables[0]?.value;
}

for (const loseTheConnection of ['end', 'break'] as const) {
  test(`a stream goes on after a second when the connection is lost (${loseTheConnection})`, async () => {
    const [clock, first, second] = [new FakeClock(), new FakeStream(), new FakeStream()];
    const { events } = follow(clock, [first.answer, second.answer]);
    const one = nextValue(events);
    await everythingPendingRuns();
    first.send('full', full(1));
    assert.equal(await one, 1);

    const two = nextValue(events);
    first[loseTheConnection]();
    assert.equal(await clock.letTheNextWaitPass(), 1_000);
    await everythingPendingRuns();
    second.send('full', full(2));

    assert.equal(await two, 2);
  });
}

test('the waits double up to thirty seconds and start again after an event', async () => {
  const [clock, first, second] = [new FakeClock(), new FakeStream(), new FakeStream()];
  const { events } = follow(clock, [refuse(503), beUnreachable, refuse(429), beUnreachable, refuse(500), refuse(408), beUnreachable, first.answer, second.answer]);
  const one = nextValue(events);
  const waits: number[] = [];
  for (let attempt = 0; attempt < 7; attempt++) waits.push(await clock.letTheNextWaitPass());
  assert.deepEqual(waits, [1_000, 2_000, 4_000, 8_000, 16_000, 30_000, 30_000]);
  await everythingPendingRuns();
  first.send('keepAlive', {});
  first.send('full', full(1));
  assert.equal(await one, 1);

  void nextValue(events);
  first.end();

  assert.equal(await clock.letTheNextWaitPass(), 1_000);
});

test('a stream that is silent for a minute is opened again', async () => {
  const [clock, first, second] = [new FakeClock(), new FakeStream(), new FakeStream()];
  const { events } = follow(clock, [first.answer, second.answer]);
  const next = nextValue(events);
  await everythingPendingRuns();

  await clock.letTheSilencePass();
  await clock.letTheNextWaitPass();
  await everythingPendingRuns();
  second.send('full', full(2));

  assert.equal(await next, 2);
  assert.equal(first.isClosedByTheClient, true);
});

test('a reader that takes its time does not lose the connection', async () => {
  const [clock, first] = [new FakeClock(), new FakeStream()];
  const { events } = follow(clock, [first.answer]);
  const one = nextValue(events);
  await everythingPendingRuns();
  first.send('full', full(1));
  await one;

  assert.equal(clock.isListeningToTheSilence, false);
});

for (const status of [401, 404]) {
  test(`a refusal with status ${status} ends the stream with its reason`, async () => {
    const { server, events } = follow(new FakeClock(), [refuse(status, 'No.')]);

    await assert.rejects(events.next(), (error) => error instanceof SignalStoreRequestError && error.status === status && error.message === 'No.');
    assert.equal(server.requests.length, 1);
  });
}

test('an aborted stream ends without an error, while it reads and while it waits', async () => {
  for (const answer of [new FakeStream().answer, beUnreachable]) {
    const abort = new AbortController();
    const { events } = follow(new FakeClock(), [answer], abort.signal);
    const next = events.next();
    await everythingPendingRuns();

    abort.abort();

    assert.equal((await next).done, true);
  }
});

test('leaving the loop closes the connection', async () => {
  const [clock, first] = [new FakeClock(), new FakeStream()];
  const { events } = follow(clock, [first.answer]);
  const one = nextValue(events);
  await everythingPendingRuns();
  first.send('full', full(1));
  await one;

  await events.return?.();

  assert.equal(first.isClosedByTheClient, true);
});

for (const lineEnd of ['\n', '\r\n', '\r']) {
  test(`an event that arrives one byte at a time is put together (${JSON.stringify(lineEnd)})`, async () => {
    const [clock, first] = [new FakeClock(), new FakeStream()];
    const { events } = follow(clock, [first.answer]);
    const next = nextValue(events);
    await everythingPendingRuns();

    const text = [': comment', 'event: full', `data: ${JSON.stringify(full('più °C'))}`, '', '', ''].join(lineEnd);
    for (const byte of new TextEncoder().encode(text)) first.sendBytes(Uint8Array.of(byte));

    assert.equal(await next, 'più °C');
  });
}

test('an event that the client does not know ends the stream with a clear error', async () => {
  const [clock, first] = [new FakeClock(), new FakeStream()];
  const { events } = follow(clock, [first.answer]);
  const next = events.next();
  await everythingPendingRuns();
  first.send('novelty', {});

  await assert.rejects(next, /does not know the event 'novelty'/);
});

test('an answer that is not an event stream ends the stream with a clear error', async () => {
  const page: Answer = () => new Response('<html>', { headers: { 'content-type': 'text/html' } });
  const { server, events } = follow(new FakeClock(), [page]);

  await assert.rejects(events.next(), /text\/html.*text\/event-stream/);
  assert.equal(server.requests.length, 1);
});

test('every lost connection tells its cause', async () => {
  const [clock, first] = [new FakeClock(), new FakeStream()];
  const server = new FakeServer(answerInOrder(beUnreachable, refuse(503, 'Moving.'), first.answer, new FakeStream().answer));
  const causes: string[] = [];
  const events = server.clientWith(clock).space('villa').streamValues(['a'], { onConnectionLost: (cause) => causes.push(cause.message) })[Symbol.asyncIterator]();
  void events.next();
  await clock.letTheNextWaitPass();
  await clock.letTheNextWaitPass();
  await everythingPendingRuns();
  first.end();
  await clock.letTheNextWaitPass();

  assert.deepEqual(causes, ['fetch failed', 'Moving.', 'The server closed the stream.']);
});

test('a refusal whose body never arrives does not stop an aborted stream from ending', async () => {
  const abort = new AbortController();
  const stalled: Answer = (request) => {
    const body = new ReadableStream({ start: (controller) => request.signal?.addEventListener('abort', () => controller.error(request.signal?.reason)) });
    return new Response(body, { status: 404, headers: { 'content-type': 'application/json' } });
  };
  const { events } = follow(new FakeClock(), [stalled], abort.signal);
  const next = events.next();
  await everythingPendingRuns();

  abort.abort();

  assert.equal((await next).done, true);
});

test('a page and the children of the tree are followed', async () => {
  const [clock, page, root, room] = [new FakeClock(), new FakeStream(), new FakeStream(), new FakeStream()];
  const server = new FakeServer(answerInOrder(page.answer, root.answer, room.answer));
  const space = server.clientWith(clock).space('villa');
  const children = { namespaces: [], variables: [] };
  const pages = space.streamVariablesPage({ text: 'temp' })[Symbol.asyncIterator]();
  const nexts = [pages.next(), space.streamChildrenOfTheRoot()[Symbol.asyncIterator]().next(), space.streamChildrenOf('room1')[Symbol.asyncIterator]().next()];
  await everythingPendingRuns();
  page.send('total', { total: 3 });
  root.send('children', children);
  room.send('children', children);

  assert.deepEqual((await Promise.all(nexts)).map(({ value }) => value), [{ kind: 'total', total: 3 }, children, children]);
  assert.deepEqual(server.requests.map((request) => request.address), [
    'http://villa/api/spaces/villa/stream/variables?text=temp',
    'http://villa/api/spaces/villa/stream/tree',
    'http://villa/api/spaces/villa/stream/tree?namespace=room1',
  ]);
});

test('the times of a reconnection are chosen by the application', async () => {
  const clock = new FakeClock();
  const server = new FakeServer(answerInOrder(beUnreachable, beUnreachable, beUnreachable, beUnreachable));
  const client = new SignalStoreClient({ address: 'http://villa', fetch: server.fetch, clock, reconnection: { shortestWait: 200, longestWait: 500 } });
  void client.space('villa').streamValues(['a'])[Symbol.asyncIterator]().next();

  assert.deepEqual([await clock.letTheNextWaitPass(), await clock.letTheNextWaitPass(), await clock.letTheNextWaitPass()], [200, 400, 500]);
});

test('the children of several nodes arrive in one stream', async () => {
  const [clock, stream] = [new FakeClock(), new FakeStream()];
  const server = new FakeServer(answerInOrder(stream.answer));
  const events = server.clientWith(clock).space('villa').streamChildrenOfNodes({ includesTheRoot: true, namespaces: ['room1'] })[Symbol.asyncIterator]();
  const next = events.next();
  await everythingPendingRuns();
  stream.send('children', { namespace: 'room1', namespaces: [], variables: [] });
  stream.send('missing', { namespace: 'room1' });

  assert.deepEqual([(await next).value, (await events.next()).value], [{ kind: 'children', namespace: 'room1', namespaces: [], variables: [] }, { kind: 'missing', namespace: 'room1' }]);
  assert.deepEqual(server.requests.map(({ method, address, body }) => ({ method, address, body })), [
    { method: 'POST', address: 'http://villa/api/spaces/villa/stream/tree', body: { includesTheRoot: true, namespaces: ['room1'] } },
  ]);
});
