import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import type { SpaceFunction } from '@signalstore/client';
import { Deletions } from '../dialogs/deletions';
import { TableHeaderComponent } from '../table/table-header.component';
import { FunctionRowComponent } from './function-row.component';
import { FunctionsStore } from './functions-store';

const consequenceOfDeleting: Readonly<Record<SpaceFunction['definition']['kind'], string>> = {
  scalar: 'This works only if no script calls it.',
  computedBody: 'The computed variables that use it as their script will stop.',
  effectBody: 'The effects that use it as their script will stop.',
};

@Component({
  selector: 'ss-functions-view',
  imports: [FunctionRowComponent, TableHeaderComponent],
  templateUrl: './functions-view.component.html',
  styleUrls: ['../table/table.scss', '../table/scripts-view.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FunctionsViewComponent {
  private readonly deletions = inject(Deletions);

  readonly columns = ['Name', 'Used as', 'Gives'];
  readonly functions = inject(FunctionsStore);

  constructor() {
    this.functions.readAgain();
  }

  edit(name: string): void {
    void this.functions.openTheBodyOf(name);
  }

  askBeforeDeleting({ name, definition }: SpaceFunction): void {
    this.deletions.askBefore({
      heading: 'Delete function',
      question: `${name} will be deleted. ${consequenceOfDeleting[definition.kind]} This cannot be undone.`,
      work: (space) => this.functions.remove(space, name),
    });
  }
}
