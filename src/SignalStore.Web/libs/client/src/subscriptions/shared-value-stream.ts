import type { LiveValuesEvent } from '../contracts/live-events.js';
import type { StreamOptions } from '../streams/resumed-event-stream.js';
import { SubscribedVariable } from './subscribed-variable.js';
import type { SubscriptionState, VariableListener } from './variable-listener.js';

export const maximumPathsPerStream = 500;

export type OpenValueStream = (paths: readonly string[], options: StreamOptions) => AsyncIterable<LiveValuesEvent>;

interface OpenConnection {
  readonly abortController: AbortController;
  readonly paths: ReadonlySet<string>;
}

export class SharedValueStream {
  private readonly variables = new Map<string, SubscribedVariable>();
  private connection: OpenConnection | undefined;
  private isUpdateScheduled = false;

  constructor(private readonly open: OpenValueStream) {}

  hasListenersOf(path: string): boolean {
    return this.variables.get(path)?.hasListeners ?? false;
  }

  hasRoom(): boolean {
    return this.pathsWithListeners().length < maximumPathsPerStream;
  }

  add(path: string, listener: VariableListener): void {
    this.scheduleTheUpdateOfTheConnection();
    const variable = this.variables.get(path) ?? new SubscribedVariable();
    this.variables.set(path, variable);
    variable.add(listener);
  }

  remove(path: string, listener: VariableListener): void {
    this.variables.get(path)?.remove(listener);
    this.scheduleTheUpdateOfTheConnection();
  }

  close(): void {
    this.closeTheConnection();
    this.variables.clear();
  }

  private pathsWithListeners(): string[] {
    return [...this.variables].filter(([, variable]) => variable.hasListeners).map(([path]) => path);
  }

  private scheduleTheUpdateOfTheConnection(): void {
    if (this.isUpdateScheduled) return;
    this.isUpdateScheduled = true;
    queueMicrotask(() => {
      this.isUpdateScheduled = false;
      this.updateTheConnection();
    });
  }

  private updateTheConnection(): void {
    const paths = this.pathsWithListeners();
    if (paths.length > 0 && paths.every((path) => this.connection?.paths.has(path))) return;
    this.closeTheConnection();
    this.forgetTheVariablesWithoutListeners();
    if (paths.length > 0) this.openAConnectionFor(paths);
  }

  private closeTheConnection(): void {
    this.connection?.abortController.abort();
    this.connection = undefined;
  }

  private forgetTheVariablesWithoutListeners(): void {
    for (const [path, variable] of this.variables) {
      if (!variable.hasListeners) this.variables.delete(path);
    }
  }

  private openAConnectionFor(paths: readonly string[]): void {
    for (const variable of this.variables.values()) {
      if (variable.hasFailed) variable.enter({ kind: 'connecting' });
    }

    this.connection = { abortController: new AbortController(), paths: new Set(paths) };
    void this.deliverTheEventsOf(this.connection);
  }

  private async deliverTheEventsOf(connection: OpenConnection): Promise<void> {
    const { signal } = connection.abortController;
    try {
      const events = this.open([...connection.paths], { signal, onConnectionLost: (cause) => this.enterEverywhere({ kind: 'reconnecting', cause }) });
      for await (const event of events) {
        if (signal.aborted) return;
        this.apply(event, connection.paths);
      }
    } catch (error) {
      if (signal.aborted) return;
      this.connection = undefined;
      this.enterEverywhere({ kind: 'failed', error: error instanceof Error ? error : new Error(String(error)) });
    }
  }

  private apply(event: LiveValuesEvent, streamedPaths: ReadonlySet<string>): void {
    for (const variable of event.variables) this.variables.get(variable.path)?.receive(variable);
    const missingPaths = event.kind === 'full' ? pathsLeftOutOf(event, streamedPaths) : event.removed;
    for (const path of missingPaths) this.variables.get(path)?.disappear();
  }

  private enterEverywhere(state: SubscriptionState): void {
    for (const variable of this.variables.values()) variable.enter(state);
  }
}

function pathsLeftOutOf(event: LiveValuesEvent, streamedPaths: ReadonlySet<string>): readonly string[] {
  const received = new Set(event.variables.map((variable) => variable.path));
  return [...streamedPaths].filter((path) => !received.has(path));
}
