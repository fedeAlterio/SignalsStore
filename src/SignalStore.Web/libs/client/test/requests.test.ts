import assert from 'node:assert/strict';
import { test } from 'node:test';
import { SignalStoreClient, SignalStoreRequestError, type SpaceClient } from '../src/index.js';
import { FakeClock } from './fake-clock.js';
import { FakeServer, refuse } from './fake-server.js';

const answer = (body: unknown) => () => Response.json(body);

test('a request carries the token, the address of the space and its body', async () => {
  const server = new FakeServer(answer({ outcomes: [{ kind: 'written', path: 'a' }] }));

  const outcome = await server.clientWith(new FakeClock()).space('villa').writeValue('a', { x: 1 });

  const [request] = server.requests;
  assert.deepEqual(outcome, { kind: 'written', path: 'a' });
  assert.equal(request?.address, 'http://villa/api/spaces/villa/values');
  assert.equal(request?.headers.get('authorization'), 'Bearer secret');
  assert.deepEqual(request?.body, { values: [{ path: 'a', value: { x: 1 } }] });
});

test('a search sends every filter, escaped', async () => {
  const server = new FakeServer(answer({ total: 0, variables: [] }));

  await server
    .clientWith(new FakeClock())
    .space('villa')
    .searchVariables({ text: '50% & più', kinds: ['plain', 'effect'], types: ['float'], tags: ['a&b'], order: 'path', skip: 0, take: 5 });

  assert.deepEqual(
    [...new URL(server.requests[0]?.address ?? '').searchParams],
    [['text', '50% & più'], ['kinds', 'plain'], ['kinds', 'effect'], ['types', 'float'], ['tags', 'a&b'], ['order', 'path'], ['skip', '0'], ['take', '5']],
  );
});

test('an answer without a body is accepted', async () => {
  const server = new FakeServer(() => new Response(null, { status: 204 }));

  await server.clientWith(new FakeClock()).space('villa').removeVariables(['a']);

  assert.equal(server.requests[0]?.address, 'http://villa/api/spaces/villa/variables/remove');
});

for (const [name, refusal, reason] of [
  ['with the reason of the server', refuse(404, "There is no space 'x'."), "There is no space 'x'."],
  ['without a reason', refuse(502), 'The server answered 502.'],
  ['with a body that is not json', () => new Response('<html>', { status: 502, headers: { 'content-type': 'application/json' } }), 'The server answered 502.'],
] as const) {
  test(`a refused request throws an error ${name}`, async () => {
    const server = new FakeServer(refusal);

    await assert.rejects(server.clientWith(new FakeClock()).listSpaces(), (error) => error instanceof SignalStoreRequestError && error.message === reason);
  });
}

const type = { kind: 'float' } as const;
const action = { source: 'a = 1;' };
const scalar = { kind: 'scalar', parameters: [], returnType: type, body: 'return 1;' } as const;
const variable = { path: 'a', definition: { kind: 'plain', type } } as const;
const metadata = { path: 'a', description: 'A', tags: [] };
const policy = { kind: 'onEveryChange' } as const;

const everyRequest: readonly [name: string, call: (space: SpaceClient) => Promise<unknown>, method: string, address: string, body?: unknown][] = [
  ['readVariables', (space) => space.readVariables(['a']), 'POST', 'variables/read', { paths: ['a'] }],
  ['searchTags', (space) => space.searchTags('ov', 200), 'GET', 'tags?text=ov&take=200'],
  ['addVariables', (space) => space.addVariables([variable], 'skip'), 'POST', 'variables', { variables: [variable], conflictPolicy: 'skip' }],
  ['checkVariablesWithoutAddingThem', (space) => space.checkVariablesWithoutAddingThem([variable]), 'POST', 'variables/check', { variables: [variable], conflictPolicy: 'fail' }],
  ['changeMetadata', (space) => space.changeMetadata([metadata]), 'PUT', 'variables/metadata', { variables: [metadata] }],
  ['resetVariables', (space) => space.resetVariables(['a']), 'POST', 'variables/reset', { paths: ['a'] }],
  ['readChildrenOfTheRoot', (space) => space.readChildrenOfTheRoot(), 'GET', 'tree'],
  ['readChildrenOf', (space) => space.readChildrenOf('n.m'), 'GET', 'tree?namespace=n.m'],
  ['setNamespaces', (space) => space.setNamespaces([{ path: 'n' }]), 'PUT', 'namespaces', { namespaces: [{ path: 'n' }] }],
  ['removeNamespaces', (space) => space.removeNamespaces(['n']), 'POST', 'namespaces/remove', { paths: ['n'] }],
  ['moveNamespaceToItsOwnGrain', (space) => space.moveNamespaceToItsOwnGrain('n'), 'POST', 'namespaces/n/move-to-its-own-grain'],
  ['bringNamespaceBackToItsParentGrain', (space) => space.bringNamespaceBackToItsParentGrain('n'), 'POST', 'namespaces/n/bring-back-to-its-parent-grain'],
  ['letEveryChildOfTheNamespaceRunOnItsOwnGrain', (space) => space.letEveryChildOfTheNamespaceRunOnItsOwnGrain('n'), 'POST', 'namespaces/n/run-every-child-on-its-own-grain'],
  ['readValuesPersistenceOfTheSpace', (space) => space.readValuesPersistenceOfTheSpace(), 'GET', 'persistence'],
  ['readValuesPersistenceOf', (space) => space.readValuesPersistenceOf('n'), 'GET', 'persistence?namespace=n'],
  ['setValuesPersistenceOfTheSpace', (space) => space.setValuesPersistenceOfTheSpace(policy), 'PUT', 'persistence', { policy }],
  ['setValuesPersistenceOf', (space) => space.setValuesPersistenceOf('n', policy), 'PUT', 'namespaces/n/persistence', { policy }],
  ['letTheNamespaceFollowTheValuesPersistenceAboveIt', (space) => space.letTheNamespaceFollowTheValuesPersistenceAboveIt('n'), 'PUT', 'namespaces/n/persistence', { policy: null }],
  ['listActions', (space) => space.listActions(), 'GET', 'actions'],
  ['setAction', (space) => space.setAction('heat', action), 'PUT', 'actions/heat', action],
  ['removeAction', (space) => space.removeAction('heat'), 'DELETE', 'actions/heat'],
  ['invokeActions', (space) => space.invokeActions([{ action: 'heat' }]), 'POST', 'actions/invoke', { invocations: [{ action: 'heat' }] }],
  ['listFunctions', (space) => space.listFunctions(), 'GET', 'functions'],
  ['setFunction', (space) => space.setFunction('One', scalar), 'PUT', 'functions/One', scalar],
  ['removeFunction', (space) => space.removeFunction('One'), 'DELETE', 'functions/One'],
];

for (const [name, call, method, address, body] of everyRequest) {
  test(`${name} calls its endpoint`, async () => {
    const server = new FakeServer(answer({}));

    await call(server.clientWith(new FakeClock()).space('villa'));

    const [request] = server.requests;
    assert.deepEqual([request?.method, request?.address, request?.body], [method, `http://villa/api/spaces/villa/${address}`, body]);
  });
}

test('spaces and units have their own endpoints', async () => {
  const server = new FakeServer(answer({}));
  const client = server.clientWith(new FakeClock());

  await client.createSpace('orders');
  await client.deleteSpace('orders');
  await client.listUnits();

  assert.deepEqual(
    server.requests.map(({ method, address }) => `${method} ${address}`),
    ['POST http://villa/api/spaces', 'DELETE http://villa/api/spaces/orders', 'GET http://villa/api/units'],
  );
});

for (const name of ['..', '.', '']) {
  test(`a name that would change the address is refused before it is sent (${JSON.stringify(name)})`, async () => {
    const server = new FakeServer(answer({}));
    const client = server.clientWith(new FakeClock());
    const space = client.space('villa');

    await assert.rejects(async () => space.removeAction(name), /not a name/);
    await assert.rejects(async () => space.removeFunction(name), /not a name/);
    await assert.rejects(async () => space.setValuesPersistenceOf(name, policy), /not a name/);
    await assert.rejects(async () => client.deleteSpace(name), /not a name/);
    assert.throws(() => client.space(name), /not a name/);
    assert.equal(server.requests.length, 0);
  });
}

for (const [address, apiPath, expected] of [
  ['http://villa', '/api', 'http://villa/api/units'],
  ['http://villa/', '/store/api/', 'http://villa/store/api/units'],
  ['http://villa/sub/', '', 'http://villa/sub/units'],
] as const) {
  test(`the api path ${JSON.stringify(apiPath)} of ${address} is joined with single slashes`, async () => {
    const server = new FakeServer(answer({}));

    await new SignalStoreClient({ address, apiPath, fetch: server.fetch }).listUnits();

    assert.equal(server.requests[0]?.address, expected);
  });
}

test('without a page an address is required', () => {
  assert.throws(() => new SignalStoreClient(), /address/);
});

test('in a page the address is the one of the page', async () => {
  const server = new FakeServer(answer({}));
  Object.defineProperty(globalThis, 'location', { value: { href: 'http://page/app/' }, configurable: true });
  try {
    await new SignalStoreClient({ apiPath: '/api', fetch: server.fetch }).listUnits();
  } finally {
    Reflect.deleteProperty(globalThis, 'location');
  }

  assert.equal(server.requests[0]?.address, '/api/units');
});

test('fetch is called as browsers want, without an owner', async () => {
  let owner: unknown = 'not called';
  const fetch = function (this: unknown) {
    owner = this;
    return Promise.resolve(Response.json({ units: [] }));
  };

  await new SignalStoreClient({ address: 'http://villa', fetch }).listUnits();

  assert.equal(owner, undefined);
});
