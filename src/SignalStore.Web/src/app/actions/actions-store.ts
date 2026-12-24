import { Injectable, inject } from '@angular/core';
import type { Action, NewAction, SpaceClient } from '@signalstore/client';
import { changedBySomeoneElse } from '../dialogs/changed-by-someone-else';
import { listReadFromTheSpace } from '../signal-store/list-read-from-the-space';
import { openSpaceOrFail } from '../spaces/open-space-or-fail';
import { SpacesStore } from '../spaces/spaces-store';

@Injectable()
export class ActionsStore {
  private readonly space = inject(SpacesStore).selected;
  private readonly list = listReadFromTheSpace('actions', (space) => space.listActions());

  readonly current = this.list.current;

  constructor() {
    this.readAgain();
  }

  readAgain(): void {
    this.list.readAgain();
  }

  async newestVersionOf(name: string, space = openSpaceOrFail(this.space())): Promise<Action> {
    const newest = (await space.listActions()).find((action) => action.name === name);
    if (newest === undefined) throw new Error(`The action ${name} no longer exists.`);
    return newest;
  }

  async add(action: NewAction): Promise<void> {
    const space = openSpaceOrFail(this.space());
    const stored = await space.listActions();
    if (stored.some(({ name }) => name === action.name)) throw new Error(`An action named ${action.name} already exists.`);
    await this.setIn(space, action);
  }

  async change(opened: Action, changed: NewAction): Promise<void> {
    const space = openSpaceOrFail(this.space());
    const stored = await this.newestVersionOf(opened.name, space);
    if (JSON.stringify(stored) !== JSON.stringify(opened)) throw changedBySomeoneElse('action');
    await this.setIn(space, changed);
  }

  private async setIn(space: SpaceClient, { name, definition }: NewAction): Promise<void> {
    await space.setAction(name, definition);
    this.readAgain();
  }
}
