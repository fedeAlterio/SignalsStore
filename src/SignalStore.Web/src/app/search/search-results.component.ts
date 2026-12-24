import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { VariableRowComponent } from '../table/variable-row.component';
import { TreeStore } from '../tree/tree-store';
import { declaredTypeOf } from '../values/variable-types';
import { FoundNamespaceRowComponent } from './found-namespace-row.component';
import { numberFoundIn, numberOfPages } from './page-of-variables';
import { SearchStore, rowsPerPage } from './search-store';

@Component({
  selector: 'ss-search-results',
  imports: [FoundNamespaceRowComponent, VariableRowComponent],
  template: `
    @for (namespace of search.page().namespaces?.namespaces; track namespace.path) {
      <ss-found-namespace-row [namespace]="namespace" (opened)="showInTheTree(namespace.path)" />
    }
    @for (variable of search.page().variables; track variable.path) {
      <ss-variable-row [name]="variable.path" [path]="variable.path" [kind]="variable.definition.kind" [type]="typeOf(variable)" [variable]="variable" />
    }
    @if (search.page().variables === undefined || found() === undefined) {
      <p class="muted nothing">Searching…</p>
    } @else if (found() === 0) {
      <p class="muted nothing">Nothing matches.</p>
    }
    @if (pages(); as pages) {
      @if (pages > 1) {
        <nav class="pager" aria-label="Pages">
          <button type="button" class="button" [disabled]="search.pageIndex() === 0" (click)="turn(-1)">Previous</button>
          <span class="muted">Page {{ search.pageIndex() + 1 }} of {{ pages }}</span>
          <button type="button" class="button" [disabled]="search.pageIndex() + 1 >= pages" (click)="turn(1)">Next</button>
        </nav>
      }
    }
  `,
  styles: `
    .nothing { padding: 32px; text-align: center; }
    .pager { display: flex; align-items: center; justify-content: center; gap: 12px; padding: 12px; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchResultsComponent {
  readonly search = inject(SearchStore);
  private readonly tree = inject(TreeStore);
  readonly typeOf = declaredTypeOf;
  readonly found = computed(() => numberFoundIn(this.search.page()));
  readonly pages = computed(() => numberOfPages(this.search.page(), rowsPerPage));

  showInTheTree(namespacePath: string): void {
    this.search.clear();
    this.tree.reveal(namespacePath);
  }

  turn(step: number): void {
    this.search.pageIndex.update((index) => index + step);
  }
}
