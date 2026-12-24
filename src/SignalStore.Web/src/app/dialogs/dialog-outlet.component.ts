import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FunctionBodyDialogComponent } from '../functions/function-body-dialog.component';
import { FunctionsStore } from '../functions/functions-store';
import { SignalStoreConnection } from '../signal-store/signal-store-connection';
import { SpacesStore } from '../spaces/spaces-store';
import { VariableActions } from '../table/variable-actions';
import { TreeStore } from '../tree/tree-store';
import { VariableDetailsStore } from '../tree/variable-details-store';
import { ConfirmationDialogComponent } from './confirmation-dialog.component';
import { NamespaceDialogComponent } from './namespace-dialog.component';
import { NewSpaceDialogComponent } from './new-space-dialog.component';
import { OpenDialog } from './open-dialog';
import { TokenDialogComponent } from './token-dialog.component';
import { ValueDialogComponent } from './value-dialog.component';
import { ValuesPersistenceDialogComponent } from './values-persistence-dialog.component';
import { VariableDialogComponent } from './variable-dialog.component';
import { WholeValueDialogComponent } from './whole-value-dialog.component';

@Component({
  selector: 'ss-dialog-outlet',
  imports: [ConfirmationDialogComponent, FunctionBodyDialogComponent, NamespaceDialogComponent, NewSpaceDialogComponent, TokenDialogComponent, ValueDialogComponent, ValuesPersistenceDialogComponent, VariableDialogComponent, WholeValueDialogComponent],
  template: `
    @if (dialog.current(); as current) {
      @switch (current.kind) {
        @case ('variable') {
          <ss-variable-dialog [edited]="current.edited" (saved)="showTheVariable($event)" (closed)="dialog.close()" />
        }
        @case ('value') {
          <ss-value-dialog [variable]="current.variable" (closed)="dialog.close()" />
        }
        @case ('wholeValue') {
          <ss-whole-value-dialog [variable]="current.variable" (write)="writeTheNewestValueOf(current.variable.path)" (closed)="dialog.close()" />
        }
        @case ('namespace') {
          <ss-namespace-dialog [edited]="current.edited" (created)="showTheNamespace($event)" (closed)="dialog.close()" />
        }
        @case ('valuesPersistence') {
          <ss-values-persistence-dialog [namespacePath]="current.namespacePath" (closed)="dialog.close()" />
        }
        @case ('newSpace') {
          <ss-new-space-dialog (created)="showTheSpace($event)" (closed)="dialog.close()" />
        }
        @case ('confirmation') {
          <ss-confirmation-dialog [confirmation]="current.confirmation" (closed)="dialog.close()" />
        }
      }
    }
    @if (functions.edited(); as edited) {
      <ss-function-body-dialog [edited]="edited" (closed)="functions.edited.set(undefined)" />
    }
    @if (connection.needsAnotherToken()) {
      <ss-token-dialog />
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DialogOutletComponent {
  private readonly spaces = inject(SpacesStore);
  private readonly tree = inject(TreeStore);
  private readonly details = inject(VariableDetailsStore);
  private readonly actions = inject(VariableActions);

  readonly dialog = inject(OpenDialog);
  readonly functions = inject(FunctionsStore);
  readonly connection = inject(SignalStoreConnection);

  writeTheNewestValueOf(path: string): void {
    this.dialog.close();
    this.actions.writeTheValueOf(path);
  }

  showTheVariable(path: string): void {
    this.showTheNamespace(path.split('.').slice(0, -1).join('.'));
    this.details.readAgain(path);
  }

  showTheNamespace(path: string): void {
    if (path !== '') this.tree.showWhatIsIn(path);
    this.dialog.close();
  }

  showTheSpace(name: string): void {
    this.spaces.showTheNewSpace(name);
    this.dialog.close();
  }
}
