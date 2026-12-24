import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { SearchResultsComponent } from '../search/search-results.component';
import { SearchStore } from '../search/search-store';
import { TableHeaderComponent } from '../table/table-header.component';
import { VariableActions } from '../table/variable-actions';
import { ToolbarComponent } from '../toolbar/toolbar.component';
import { TreeStore } from './tree-store';
import { VariableTreeComponent } from './variable-tree.component';

@Component({
  selector: 'ss-variables-view',
  imports: [SearchResultsComponent, TableHeaderComponent, ToolbarComponent, VariableTreeComponent],
  template: `
    <ss-toolbar />
    <main class="table" role="table" aria-label="Variables">
      <ss-table-header table="variables" [labels]="columns" [columnsShownWhenNarrow]="2" />
      @if (search.isActive()) {
        <ss-search-results />
      } @else if (tree.isLoading()) {
        <p class="view-message muted">Loading…</p>
      } @else if (tree.rows().length === 0) {
        <div class="view-message">
          <p class="muted">This space has no variables yet.</p>
          <button type="button" class="button button--primary" (click)="actions.addAVariable()">Create the first one</button>
        </div>
      } @else {
        <ss-variable-tree />
      }
    </main>
  `,
  styleUrls: ['../table/table.scss', './variables-view.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class VariablesViewComponent {
  readonly columns = ['Name', 'Value', 'Description', 'Tags', 'Type', 'Last changed'];
  readonly search = inject(SearchStore);
  readonly tree = inject(TreeStore);
  readonly actions = inject(VariableActions);
}
