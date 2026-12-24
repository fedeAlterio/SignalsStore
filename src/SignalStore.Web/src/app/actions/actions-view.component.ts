import { ChangeDetectionStrategy, Component, computed, inject, linkedSignal } from '@angular/core';
import type { Action, SpaceClient } from '@signalstore/client';
import { Deletions } from '../dialogs/deletions';
import { OpenDialog } from '../dialogs/open-dialog';
import { Notifications } from '../notifications/notifications';
import { IconComponent } from '../shared/icon.component';
import { messageOf } from '../signal-store/message-of';
import { SpacesStore } from '../spaces/spaces-store';
import { TableHeaderComponent } from '../table/table-header.component';
import { ActionDialogComponent, type EditedAction } from './action-dialog.component';
import { ActionRowComponent } from './action-row.component';
import { ActionsStore } from './actions-store';
import { RunActionDialogComponent } from './run-action-dialog.component';

type DialogOfAnAction = { readonly kind: 'edit'; readonly edited: EditedAction } | { readonly kind: 'run'; readonly action: Action };

@Component({
  selector: 'ss-actions-view',
  imports: [ActionDialogComponent, ActionRowComponent, IconComponent, RunActionDialogComponent, TableHeaderComponent],
  templateUrl: './actions-view.component.html',
  styleUrls: ['../table/table.scss', '../table/scripts-view.scss'],
  providers: [ActionsStore],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ActionsViewComponent {
  private readonly space = inject(SpacesStore).selected;
  private readonly nameOfTheSpace = computed(() => this.space()?.name);
  private readonly deletions = inject(Deletions);
  private readonly openDialog = inject(OpenDialog);
  private readonly notifications = inject(Notifications);

  readonly columns = ['Name', 'Writes', 'Runs when'];
  readonly actions = inject(ActionsStore);
  readonly dialog = linkedSignal<string | undefined, DialogOfAnAction | undefined>({ source: this.nameOfTheSpace, computation: () => undefined });

  add(): void {
    this.dialog.set({ kind: 'edit', edited: { kind: 'new' } });
  }

  edit(name: string): void {
    void this.showTheNewestVersionOf(name, (action) => ({ kind: 'edit', edited: { kind: 'existing', action } }));
  }

  run(name: string): void {
    void this.showTheNewestVersionOf(name, (action) => ({ kind: 'run', action }));
  }

  askBeforeDeleting(name: string): void {
    const work = async (space: SpaceClient) => {
      await space.removeAction(name);
      this.actions.readAgain();
    };
    this.deletions.askBefore({ heading: 'Delete action', question: `${name} will be deleted. This cannot be undone.`, work });
  }

  private async showTheNewestVersionOf(name: string, dialogFor: (action: Action) => DialogOfAnAction): Promise<void> {
    const nameOfTheSpace = this.nameOfTheSpace();
    try {
      const action = await this.actions.newestVersionOf(name);
      if (this.nameOfTheSpace() === nameOfTheSpace && this.dialog() === undefined && this.openDialog.current() === undefined) this.dialog.set(dialogFor(action));
    } catch (error) {
      this.notifications.tellAProblem(messageOf(error));
      this.actions.readAgain();
    }
  }
}
