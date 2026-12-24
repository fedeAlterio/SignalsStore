import { Injectable, computed, inject, linkedSignal } from '@angular/core';
import type { FunctionChange, SpaceClient, SpaceFunction } from '@signalstore/client';
import { changedBySomeoneElse } from '../dialogs/changed-by-someone-else';
import { OpenDialog } from '../dialogs/open-dialog';
import { PageAddress } from '../navigation/page-address';
import type { Place } from '../navigation/place';
import { Notifications } from '../notifications/notifications';
import { listReadFromTheSpace } from '../signal-store/list-read-from-the-space';
import { messageOf } from '../signal-store/message-of';
import { openSpaceOrFail } from '../spaces/open-space-or-fail';
import { SpacesStore } from '../spaces/spaces-store';

@Injectable()
export class FunctionsStore {
  private readonly address = inject(PageAddress);
  private readonly space = inject(SpacesStore).selected;
  private readonly dialog = inject(OpenDialog);
  private readonly notifications = inject(Notifications);
  private readonly list = listReadFromTheSpace('functions', (space) => space.listFunctions());

  readonly current = this.list.current;
  readonly all = computed<readonly SpaceFunction[]>(() => {
    const current = this.current();
    return current.kind === 'read' ? current.items : [];
  });
  readonly edited = linkedSignal<Place, SpaceFunction | undefined>({ source: this.address.place, computation: () => undefined });

  readAgain(): void {
    this.list.readAgain();
  }

  async openTheBodyOf(name: string): Promise<void> {
    const [place, dialog] = [this.address.place(), this.dialog.current()];
    try {
      const newest = await this.newestVersionOf(name, openSpaceOrFail(this.space()));
      if (this.address.place() === place && this.dialog.current() === dialog && this.edited() === undefined) this.edited.set(newest);
    } catch (error) {
      this.notifications.tellAProblem(messageOf(error));
      this.readAgain();
    }
  }

  async saveTheBody(opened: SpaceFunction, body: string): Promise<void> {
    const space = openSpaceOrFail(this.space());
    const { name, definition } = await this.newestVersionOf(opened.name, space);
    if (definition.body !== opened.definition.body) throw changedBySomeoneElse('function');
    const change = await space.setFunction(name, { ...definition, body });
    this.tellWhatTheChangeStopped(change);
    this.readAgain();
  }

  async remove(space: SpaceClient, name: string): Promise<void> {
    try {
      this.tellWhatTheChangeStopped(await space.removeFunction(name));
    } finally {
      this.readAgain();
    }
  }

  private async newestVersionOf(name: string, space: SpaceClient): Promise<SpaceFunction> {
    const newest = (await space.listFunctions()).find((other) => other.name === name);
    if (newest === undefined) throw new Error(`The function ${name} no longer exists.`);
    return newest;
  }

  private tellWhatTheChangeStopped(change: FunctionChange): void {
    if (change.warning !== undefined) this.notifications.tellAProblemUntilDismissed(change.warning);
  }
}
