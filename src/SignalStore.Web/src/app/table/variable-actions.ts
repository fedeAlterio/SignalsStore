import { Injectable, inject } from '@angular/core';
import type { Namespace, SpaceClient, Variable } from '@signalstore/client';
import { Deletions } from '../dialogs/deletions';
import { OpenDialog, type Dialog } from '../dialogs/open-dialog';
import { PageAddress } from '../navigation/page-address';
import { Notifications } from '../notifications/notifications';
import { messageOf } from '../signal-store/message-of';
import { SignalStoreConnection } from '../signal-store/signal-store-connection';
import { SpacesStore } from '../spaces/spaces-store';

@Injectable()
export class VariableActions {
  private readonly address = inject(PageAddress);
  private readonly spaces = inject(SpacesStore);
  private readonly connection = inject(SignalStoreConnection);
  private readonly deletions = inject(Deletions);
  private readonly dialog = inject(OpenDialog);
  private readonly notifications = inject(Notifications);

  edit(path: string): void {
    void this.showTheNewestVersionOf(path, (variable) => ({ kind: 'variable', edited: { kind: 'existing', variable } }));
  }

  writeTheValueOf(path: string): void {
    void this.showTheNewestVersionOf(path, (variable) => ({ kind: 'value', variable }));
  }

  showTheWholeValueOf(path: string): void {
    void this.showTheNewestVersionOf(path, (variable) => ({ kind: 'wholeValue', variable }));
  }

  addAVariable(inNamespace?: string): void {
    this.dialog.show({ kind: 'variable', edited: { kind: 'new', inNamespace } });
  }

  addANamespace(inNamespace?: string): void {
    this.dialog.show({ kind: 'namespace', edited: { kind: 'new', inNamespace } });
  }

  describe(namespace: Namespace): void {
    this.dialog.show({ kind: 'namespace', edited: { kind: 'existing', namespace } });
  }

  chooseHowValuesAreSaved(namespacePath?: string): void {
    this.dialog.show({ kind: 'valuesPersistence', namespacePath });
  }

  deleteTheVariable(path: string): void {
    this.deletions.askBefore({ heading: 'Delete variable', question: `${path} and its value will be deleted. This cannot be undone.`, work: (space) => space.removeVariables([path]) });
  }

  deleteTheNamespace(path: string): void {
    this.deletions.askBefore({ heading: 'Delete namespace', question: `${path} and every namespace and variable in it will be deleted. This cannot be undone.`, work: (space) => space.removeNamespaces([path]) });
  }

  deleteTheSpace(): void {
    const { name } = this.spaces.selected() ?? {};
    if (name === undefined) return;
    const work = async () => {
      await this.connection.client().deleteSpace(name);
      this.spaces.leaveTheDeletedSpace(name);
    };
    this.deletions.askBefore({ heading: 'Delete space', question: `The space ${name} and everything in it will be deleted. This cannot be undone.`, work });
  }

  moveToItsOwnGrain(path: string): void {
    void this.runAndTell(`${path} now runs on its own grain.`, (space) => space.moveNamespaceToItsOwnGrain(path));
  }

  bringBackToItsParentGrain(path: string): void {
    void this.runAndTell(`${path} now runs with the namespace above it.`, (space) => space.bringNamespaceBackToItsParentGrain(path));
  }

  private async showTheNewestVersionOf(path: string, dialogFor: (variable: Variable) => Dialog): Promise<void> {
    const [space, place] = [this.spaces.selected(), this.address.place()];
    if (space === undefined) return;
    try {
      const [variable] = await space.readVariables([path]);
      if (this.address.place() !== place || this.dialog.current() !== undefined) return;
      if (variable === undefined) this.notifications.tellAProblem(`${path} no longer exists.`);
      else this.dialog.show(dialogFor(variable));
    } catch (error) {
      this.notifications.tellAProblem(messageOf(error));
    }
  }

  private async runAndTell(done: string, work: (space: SpaceClient) => Promise<void>): Promise<void> {
    const space = this.spaces.selected();
    if (space === undefined) return;
    try {
      await work(space);
      this.notifications.tell(done);
    } catch (error) {
      this.notifications.tellAProblem(messageOf(error));
    }
  }
}
