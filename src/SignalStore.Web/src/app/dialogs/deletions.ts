import { Injectable, inject } from '@angular/core';
import type { SpaceClient } from '@signalstore/client';
import { SignalStoreConnection } from '../signal-store/signal-store-connection';
import { SpacesStore } from '../spaces/spaces-store';
import { OpenDialog } from './open-dialog';

export interface Deletion {
  readonly heading: string;
  readonly question: string;
  readonly work: (space: SpaceClient) => Promise<void>;
}

@Injectable()
export class Deletions {
  private readonly space = inject(SpacesStore).selected;
  private readonly connection = inject(SignalStoreConnection);
  private readonly dialog = inject(OpenDialog);

  askBefore({ heading, question, work }: Deletion): void {
    const name = this.space()?.name;
    if (name !== undefined) this.dialog.show({ kind: 'confirmation', confirmation: { heading, question, confirmLabel: 'Delete', work: () => work(this.connection.client().space(name)) } });
  }
}
