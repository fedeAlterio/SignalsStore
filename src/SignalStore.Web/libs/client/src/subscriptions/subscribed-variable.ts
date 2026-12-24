import type { LiveValue } from '../contracts/live-events.js';
import { tellTheState, tellTheValue, type SubscriptionState, type VariableListener } from './variable-listener.js';

export class SubscribedVariable {
  private readonly newcomers = new Set<VariableListener>();
  private readonly listeners = new Set<VariableListener>();
  private latest: LiveValue | undefined;
  private state: SubscriptionState = { kind: 'connecting' };

  get hasListeners(): boolean {
    return this.newcomers.size + this.listeners.size > 0;
  }

  get hasFailed(): boolean {
    return this.state.kind === 'failed';
  }

  add(listener: VariableListener): void {
    this.newcomers.add(listener);
    queueMicrotask(() => {
      if (this.newcomers.delete(listener)) this.welcome(listener);
    });
  }

  remove(listener: VariableListener): void {
    this.newcomers.delete(listener);
    this.listeners.delete(listener);
  }

  receive(variable: LiveValue): void {
    const isNew = variable.changedAt !== this.latest?.changedAt || variable.error !== this.latest.error;
    this.latest = variable;
    this.enter({ kind: 'live' });
    if (isNew) for (const listener of [...this.listeners]) tellTheValue(listener, variable);
  }

  disappear(): void {
    this.latest = undefined;
    this.enter({ kind: 'missing' });
  }

  enter(state: SubscriptionState): void {
    if (state.kind === this.state.kind) return;
    this.state = state;
    for (const listener of [...this.listeners]) tellTheState(listener, state);
  }

  private welcome(listener: VariableListener): void {
    this.listeners.add(listener);
    const { state, latest } = this;
    tellTheState(listener, state);
    if (latest !== undefined) tellTheValue(listener, latest);
  }
}
