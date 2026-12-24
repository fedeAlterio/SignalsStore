import assert from 'node:assert/strict';
import { mock, test } from 'node:test';
import type { SpaceClient } from '../src/index.js';
import { everythingPendingRuns, FakeClock } from './fake-clock.js';
import { answerInOrder, FakeServer, FakeStream, refuse } from './fake-server.js';

const live = (path: string, value: unknown, second = 0) => ({ path, value, changedAt: `2026-01-01T00:00:0${second}Z` });

class Villa {
  readonly clock = new FakeClock();
  readonly streams: FakeStream[] = [];
  readonly server = new FakeServer((request) => {
    const stream = new FakeStream();
    this.streams.push(stream);
    return stream.answer(request);
  });
  readonly space: SpaceClient = this.server.clientWith(this.clock).space('villa');

  get streamedPaths(): string[][] {
    return this.server.requests.map((request) => (request.body as { paths: string[] }).paths);
  }

  listenTo(path: string) {
    const heard: unknown[] = [];
    const stop = this.space.subscribe(path, (value) => heard.push(value), (state) => heard.push(state.kind));
    return { heard, stop };
  }

  async sends(type: string, data: unknown): Promise<void> {
    this.last().send(type, data);
    await everythingPendingRuns();
  }

  last(): FakeStream {
    const stream = this.streams.at(-1);
    assert.ok(stream);
    return stream;
  }
}

test('the subscriptions of the same moment share one stream', async () => {
  const villa = new Villa();
  const [a, b, sameAsA] = [villa.listenTo('a'), villa.listenTo('b'), villa.listenTo('a')];
  await everythingPendingRuns();

  await villa.sends('full', { variables: [live('a', 1)] });
  await villa.sends('changed', { variables: [live('b', 2)], removed: ['a'] });

  assert.deepEqual(villa.streamedPaths, [['a', 'b']]);
  assert.deepEqual(a.heard, ['connecting', 'live', 1, 'missing']);
  assert.deepEqual(sameAsA.heard, a.heard);
  assert.deepEqual(b.heard, ['connecting', 'missing', 'live', 2]);
});

test('a listener that arrives later hears the latest value without a new stream', async () => {
  const villa = new Villa();
  villa.listenTo('a');
  await everythingPendingRuns();
  await villa.sends('full', { variables: [live('a', 1)] });

  const late = villa.listenTo('a');
  await everythingPendingRuns();

  assert.deepEqual(late.heard, ['live', 1]);
  assert.equal(villa.streams.length, 1);
});

test('a new path opens the stream again and does not repeat the values already heard', async () => {
  const villa = new Villa();
  const a = villa.listenTo('a');
  await everythingPendingRuns();
  const first = villa.last();
  first.send('full', { variables: [live('a', 1)] });
  await everythingPendingRuns();

  const b = villa.listenTo('b');
  await everythingPendingRuns();
  await villa.sends('full', { variables: [live('a', 1), live('b', 2)] });

  assert.equal(first.isClosedByTheClient, true);
  assert.deepEqual(villa.streamedPaths, [['a'], ['a', 'b']]);
  assert.deepEqual(a.heard, ['connecting', 'live', 1]);
  assert.deepEqual(b.heard, ['connecting', 'live', 2]);
});

test('the stream closes when nobody listens and an unsubscribed listener hears nothing', async () => {
  const villa = new Villa();
  const [a, b] = [villa.listenTo('a'), villa.listenTo('b')];
  await everythingPendingRuns();
  a.stop();
  await everythingPendingRuns();
  await villa.sends('full', { variables: [live('a', 1), live('b', 2)] });
  assert.deepEqual(a.heard, ['connecting']);
  assert.equal(villa.last().isClosedByTheClient, false);

  b.stop();
  b.stop();
  await everythingPendingRuns();

  assert.equal(villa.last().isClosedByTheClient, true);
});

test('leaving and coming back in the same moment keeps the stream open', async () => {
  const villa = new Villa();
  const a = villa.listenTo('a');
  await everythingPendingRuns();
  await villa.sends('full', { variables: [live('a', 1)] });

  a.stop();
  const again = villa.listenTo('a');
  await everythingPendingRuns();

  assert.equal(villa.streams.length, 1);
  assert.deepEqual(again.heard, ['live', 1]);
});

test('more than 500 paths are split in more streams', async () => {
  const villa = new Villa();
  for (let index = 0; index < 501; index++) villa.listenTo(`v${index}`);
  await everythingPendingRuns();

  assert.deepEqual(villa.streamedPaths.map((paths) => paths.length), [500, 1]);
});

test('a lost connection is told and the values come back', async () => {
  const villa = new Villa();
  const a = villa.listenTo('a');
  await everythingPendingRuns();
  await villa.sends('full', { variables: [live('a', 1)] });

  villa.last().break();
  await villa.clock.letTheNextWaitPass();
  await everythingPendingRuns();
  await villa.sends('full', { variables: [live('a', 2, 1)] });

  assert.deepEqual(a.heard, ['connecting', 'live', 1, 'reconnecting', 'live', 2]);
});

test('a refusal is told and the next subscription tries again', async () => {
  const clock = new FakeClock();
  const server = new FakeServer(refuse(404, 'No space.'));
  const space = server.clientWith(clock).space('villa');
  const errors: string[] = [];
  space.subscribe('a', () => undefined, (state) => state.kind === 'failed' && errors.push(state.error.message));
  await everythingPendingRuns();
  assert.deepEqual(errors, ['No space.']);

  space.subscribe('a', () => undefined);
  await everythingPendingRuns();

  assert.equal(server.requests.length, 2);
});

test('a listener that fails does not stop the others', async () => {
  const report = mock.method(console, 'error', () => undefined);
  const villa = new Villa();
  villa.space.subscribe('a', () => {
    throw new Error('Broken listener.');
  });
  const other = villa.listenTo('a');
  await everythingPendingRuns();
  await villa.sends('full', { variables: [live('a', 1)] });
  report.mock.restore();

  assert.deepEqual(other.heard, ['connecting', 'live', 1]);
  assert.equal(report.mock.callCount(), 1);
});

test('a path that cannot exist fails alone and leaves the open stream as it is', async () => {
  const villa = new Villa();
  const a = villa.listenTo('a');
  await everythingPendingRuns();
  await villa.sends('full', { variables: [live('a', 1)] });

  for (const path of ['bad name', 'Upper', '', 'a..b', '1a', 'a.b.c.d.e.f.g.h.i', 'x'.repeat(101)]) {
    const wrong = villa.listenTo(path);
    await everythingPendingRuns();
    assert.deepEqual(wrong.heard, ['failed'], path);
  }

  assert.deepEqual(a.heard, ['connecting', 'live', 1]);
  assert.equal(villa.streams.length, 1);
});

test('a listener that subscribes to another path does not hear that it is missing', async () => {
  const villa = new Villa();
  let b: ReturnType<Villa['listenTo']> | undefined;
  villa.space.subscribe('a', () => (b ??= villa.listenTo('b')));
  await everythingPendingRuns();
  await villa.sends('full', { variables: [live('a', 1)] });

  await villa.sends('full', { variables: [live('a', 1), live('b', 5)] });

  assert.deepEqual(b?.heard, ['connecting', 'live', 5]);
});

test('a new attempt after a refusal starts from connecting and tells a different refusal', async () => {
  const server = new FakeServer(answerInOrder(refuse(404, 'No space.'), refuse(401, 'No token.')));
  const space = server.clientWith(new FakeClock()).space('villa');
  const heard: string[] = [];
  space.subscribe('a', () => undefined, (state) => heard.push(state.kind === 'failed' ? state.error.message : state.kind));
  await everythingPendingRuns();

  space.subscribe('b', () => undefined);
  await everythingPendingRuns();

  assert.deepEqual(heard, ['connecting', 'No space.', 'connecting', 'No token.']);
});

test('closing every subscription closes the stream and silences the listeners', async () => {
  const villa = new Villa();
  const a = villa.listenTo('a');
  await everythingPendingRuns();

  villa.space.closeEverySubscription();
  await everythingPendingRuns();

  assert.equal(villa.last().isClosedByTheClient, true);
  assert.equal(villa.streams.length, 1);
  assert.deepEqual(a.heard, ['connecting']);
});
