import type { FollowedTreeNodes, LiveTreeChildren, LiveTreeNodesEvent, LiveValue, LiveValuesEvent, LiveVariablesPageEvent } from './contracts/live-events.js';
import type { ValuesPersistenceInUse, ValuesPersistencePolicy } from './contracts/persistence.js';
import type { Action, ActionDefinition, ActionInvocation, ActionOutcome, FunctionChange, FunctionDefinition, SpaceFunction } from './contracts/scripts.js';
import type { NewNamespace, TreeChildren } from './contracts/tree.js';
import type { JsonValue, ValueWrite, WriteOutcome } from './contracts/values.js';
import type { AddedVariables, NewVariable, Variable, VariableConflictPolicy, VariableMetadata, VariablesPage, VariablesPageQuery } from './contracts/variables.js';
import { addressSegment } from './requests/addresses.js';
import type { ApiRequest, ApiRequests } from './requests/api-requests.js';
import { withTheQuery, type QueryParameters } from './requests/query.js';
import type { EventStreamSettings } from './streams/event-stream-settings.js';
import { readLiveTreeChildren, readLiveTreeNodesEvents, readLiveValuesEvents, readLiveVariablesPageEvents } from './streams/live-event-reading.js';
import { followEvents, type StreamOptions } from './streams/resumed-event-stream.js';
import type { ServerSentEvent } from './streams/server-sent-events.js';
import { ValueSubscriptions } from './subscriptions/value-subscriptions.js';
import type { SubscriptionState } from './subscriptions/variable-listener.js';

export class SpaceClient {
  private readonly address: string;
  private readonly subscriptions = new ValueSubscriptions((paths, options) => this.streamValues(paths, options));

  constructor(
    readonly name: string,
    private readonly api: ApiRequests,
    private readonly streams: EventStreamSettings,
  ) {
    this.address = `spaces/${addressSegment(name)}`;
  }

  subscribe(path: string, onValue: (value: JsonValue, variable: LiveValue) => void, onState?: (state: SubscriptionState) => void): () => void {
    return this.subscriptions.subscribe(path, { onValue, onState });
  }

  closeEverySubscription(): void {
    this.subscriptions.close();
  }

  async readVariables(paths: readonly string[]): Promise<readonly Variable[]> {
    return (await this.sendAndRead<{ variables: Variable[] }>('POST', 'variables/read', { paths })).variables;
  }

  searchVariables(query: VariablesPageQuery = {}): Promise<VariablesPage> {
    return this.sendAndRead('GET', withTheQuery('variables/search', { ...query }));
  }

  async searchTags(text = '', take?: number): Promise<readonly string[]> {
    return (await this.sendAndRead<{ tags: string[] }>('GET', withTheQuery('tags', { text, take }))).tags;
  }

  addVariables(variables: readonly NewVariable[], conflictPolicy: VariableConflictPolicy = 'fail'): Promise<AddedVariables> {
    return this.sendAndRead('POST', 'variables', { variables, conflictPolicy });
  }

  async checkVariablesWithoutAddingThem(variables: readonly NewVariable[], conflictPolicy: VariableConflictPolicy = 'fail'): Promise<readonly Variable[]> {
    return (await this.sendAndRead<{ variables: Variable[] }>('POST', 'variables/check', { variables, conflictPolicy })).variables;
  }

  changeMetadata(variables: readonly VariableMetadata[]): Promise<void> {
    return this.send('PUT', 'variables/metadata', { variables });
  }

  resetVariables(paths: readonly string[]): Promise<void> {
    return this.send('POST', 'variables/reset', { paths });
  }

  removeVariables(paths: readonly string[]): Promise<void> {
    return this.send('POST', 'variables/remove', { paths });
  }

  async writeValue(path: string, value: JsonValue): Promise<WriteOutcome> {
    const [outcome] = await this.writeValues([{ path, value }]);
    if (outcome === undefined) throw new Error(`The server did not say what happened to '${path}'.`);
    return outcome;
  }

  async writeValues(values: readonly ValueWrite[]): Promise<readonly WriteOutcome[]> {
    return (await this.sendAndRead<{ outcomes: WriteOutcome[] }>('POST', 'values', { values })).outcomes;
  }

  readChildrenOfTheRoot(): Promise<TreeChildren> {
    return this.sendAndRead('GET', 'tree');
  }

  readChildrenOf(namespacePath: string): Promise<TreeChildren> {
    return this.sendAndRead('GET', withTheQuery('tree', { namespace: namespacePath }));
  }

  setNamespaces(namespaces: readonly NewNamespace[]): Promise<void> {
    return this.send('PUT', 'namespaces', { namespaces });
  }

  removeNamespaces(paths: readonly string[]): Promise<void> {
    return this.send('POST', 'namespaces/remove', { paths });
  }

  async moveNamespaceToItsOwnGrain(path: string): Promise<void> {
    return this.send('POST', namespaceAddress(path, 'move-to-its-own-grain'));
  }

  async bringNamespaceBackToItsParentGrain(path: string): Promise<void> {
    return this.send('POST', namespaceAddress(path, 'bring-back-to-its-parent-grain'));
  }

  async letEveryChildOfTheNamespaceRunOnItsOwnGrain(path: string): Promise<void> {
    return this.send('POST', namespaceAddress(path, 'run-every-child-on-its-own-grain'));
  }

  readValuesPersistenceOfTheSpace(): Promise<ValuesPersistenceInUse> {
    return this.sendAndRead('GET', 'persistence');
  }

  readValuesPersistenceOf(namespacePath: string): Promise<ValuesPersistenceInUse> {
    return this.sendAndRead('GET', withTheQuery('persistence', { namespace: namespacePath }));
  }

  setValuesPersistenceOfTheSpace(policy: ValuesPersistencePolicy): Promise<void> {
    return this.send('PUT', 'persistence', { policy });
  }

  async setValuesPersistenceOf(namespacePath: string, policy: ValuesPersistencePolicy): Promise<void> {
    return this.send('PUT', namespaceAddress(namespacePath, 'persistence'), { policy });
  }

  async letTheNamespaceFollowTheValuesPersistenceAboveIt(namespacePath: string): Promise<void> {
    return this.send('PUT', namespaceAddress(namespacePath, 'persistence'), { policy: null });
  }

  async listActions(): Promise<readonly Action[]> {
    return (await this.sendAndRead<{ actions: Action[] }>('GET', 'actions')).actions;
  }

  async setAction(name: string, definition: ActionDefinition): Promise<void> {
    return this.send('PUT', actionAddress(name), definition);
  }

  async removeAction(name: string): Promise<void> {
    return this.send('DELETE', actionAddress(name));
  }

  async invokeActions(invocations: readonly ActionInvocation[]): Promise<readonly ActionOutcome[]> {
    return (await this.sendAndRead<{ outcomes: ActionOutcome[] }>('POST', 'actions/invoke', { invocations })).outcomes;
  }

  async listFunctions(): Promise<readonly SpaceFunction[]> {
    return (await this.sendAndRead<{ functions: SpaceFunction[] }>('GET', 'functions')).functions;
  }

  async setFunction(name: string, definition: FunctionDefinition): Promise<FunctionChange> {
    return this.sendAndRead('PUT', functionAddress(name), definition);
  }

  async removeFunction(name: string): Promise<FunctionChange> {
    return this.sendAndRead('DELETE', functionAddress(name));
  }

  streamValues(paths: readonly string[], options: StreamOptions = {}): AsyncIterable<LiveValuesEvent> {
    return readLiveValuesEvents(this.follow({ method: 'POST', address: 'stream/values', body: { paths } }, options));
  }

  streamVariablesPage(query: VariablesPageQuery = {}, options: StreamOptions = {}): AsyncIterable<LiveVariablesPageEvent> {
    return readLiveVariablesPageEvents(this.followTheAddress('stream/variables', { ...query }, options));
  }

  streamChildrenOfTheRoot(options: StreamOptions = {}): AsyncIterable<LiveTreeChildren> {
    return readLiveTreeChildren(this.followTheAddress('stream/tree', {}, options));
  }

  streamChildrenOf(namespacePath: string, options: StreamOptions = {}): AsyncIterable<LiveTreeChildren> {
    return readLiveTreeChildren(this.followTheAddress('stream/tree', { namespace: namespacePath }, options));
  }

  streamChildrenOfNodes(nodes: FollowedTreeNodes, options: StreamOptions = {}): AsyncIterable<LiveTreeNodesEvent> {
    return readLiveTreeNodesEvents(this.follow({ method: 'POST', address: 'stream/tree', body: nodes }, options));
  }

  private followTheAddress(address: string, parameters: QueryParameters, options: StreamOptions): AsyncIterable<ServerSentEvent> {
    return this.follow({ method: 'GET', address: withTheQuery(address, parameters) }, options);
  }

  private follow(request: ApiRequest, options: StreamOptions): AsyncIterable<ServerSentEvent> {
    return followEvents((signal) => this.api.open({ ...request, address: this.at(request.address), signal }), this.streams, options);
  }

  private sendAndRead<TAnswer>(method: ApiRequest['method'], address: string, body?: unknown): Promise<TAnswer> {
    return this.api.sendAndRead({ method, address: this.at(address), body });
  }

  private send(method: ApiRequest['method'], address: string, body?: unknown): Promise<void> {
    return this.api.send({ method, address: this.at(address), body });
  }

  private at(address: string): string {
    return `${this.address}/${address}`;
  }
}

function namespaceAddress(path: string, operation: string): string {
  return `namespaces/${addressSegment(path)}/${operation}`;
}

function actionAddress(name: string): string {
  return `actions/${addressSegment(name)}`;
}

function functionAddress(name: string): string {
  return `functions/${addressSegment(name)}`;
}
