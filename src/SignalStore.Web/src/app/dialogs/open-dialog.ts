import { Injectable, inject, linkedSignal } from '@angular/core';
import type { Namespace, Variable } from '@signalstore/client';
import { PageAddress } from '../navigation/page-address';
import type { Place } from '../navigation/place';

export interface Confirmation {
  readonly heading: string;
  readonly question: string;
  readonly confirmLabel: string;
  readonly work: () => Promise<void>;
}

export type EditedVariable = { readonly kind: 'new'; readonly inNamespace: string | undefined } | { readonly kind: 'existing'; readonly variable: Variable };

export type EditedNamespace = { readonly kind: 'new'; readonly inNamespace: string | undefined } | { readonly kind: 'existing'; readonly namespace: Namespace };

export type Dialog =
  | { readonly kind: 'variable'; readonly edited: EditedVariable }
  | { readonly kind: 'value'; readonly variable: Variable }
  | { readonly kind: 'wholeValue'; readonly variable: Variable }
  | { readonly kind: 'namespace'; readonly edited: EditedNamespace }
  | { readonly kind: 'valuesPersistence'; readonly namespacePath: string | undefined }
  | { readonly kind: 'newSpace' }
  | { readonly kind: 'confirmation'; readonly confirmation: Confirmation };

@Injectable()
export class OpenDialog {
  private readonly dialog = linkedSignal<Place, Dialog | undefined>({ source: inject(PageAddress).place, computation: () => undefined });

  readonly current = this.dialog.asReadonly();

  show(dialog: Dialog): void {
    this.dialog.set(dialog);
  }

  close(): void {
    this.dialog.set(undefined);
  }
}
