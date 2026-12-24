import type { LiveTreeChildren, LiveTreeNodesEvent, LiveValuesEvent, LiveVariablesPageEvent } from '../contracts/live-events.js';
import type { ServerSentEvent } from './server-sent-events.js';

export async function* readLiveValuesEvents(events: AsyncIterable<ServerSentEvent>): AsyncGenerator<LiveValuesEvent, void> {
  for await (const event of events) yield readTheEvent<LiveValuesEvent>(event, ['full', 'changed']);
}

export async function* readLiveVariablesPageEvents(events: AsyncIterable<ServerSentEvent>): AsyncGenerator<LiveVariablesPageEvent, void> {
  for await (const event of events) yield readTheEvent<LiveVariablesPageEvent>(event, ['total', 'namespaces', 'page', 'changed']);
}

export async function* readLiveTreeChildren(events: AsyncIterable<ServerSentEvent>): AsyncGenerator<LiveTreeChildren, void> {
  for await (const event of events) {
    const { namespaces, variables } = readTheEvent<{ readonly kind: 'children' } & LiveTreeChildren>(event, ['children']);
    yield { namespaces, variables };
  }
}

export async function* readLiveTreeNodesEvents(events: AsyncIterable<ServerSentEvent>): AsyncGenerator<LiveTreeNodesEvent, void> {
  for await (const event of events) yield readTheEvent<LiveTreeNodesEvent>(event, ['children', 'missing']);
}

function readTheEvent<TEvent extends { readonly kind: string }>(event: ServerSentEvent, kinds: readonly TEvent['kind'][]): TEvent {
  if (!kinds.includes(event.type)) throw new Error(`This client does not know the event '${event.type}': update it to the version of the server.`);
  return { kind: event.type, ...JSON.parse(event.data) } as TEvent;
}
