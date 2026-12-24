import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { indentationWithoutAnArrow } from '../table/indentation';
import { NamespaceRowComponent } from '../table/namespace-row.component';
import { ScrolledToWhenRevealedDirective } from './scrolled-to-when-revealed.directive';
import { TreeStore } from './tree-store';
import { TreeVariableRowComponent } from './tree-variable-row.component';

@Component({
  selector: 'ss-variable-tree',
  imports: [NamespaceRowComponent, ScrolledToWhenRevealedDirective, TreeVariableRowComponent],
  template: `
    @for (row of tree.rows(); track row.key) {
      @switch (row.kind) {
        @case ('namespace') {
          <ss-namespace-row [ssScrolledToWhenRevealed]="row.namespace.path" [namespace]="row.namespace" [depth]="row.depth" [isExpanded]="row.isExpanded" (toggled)="tree.toggle(row.namespace.path)" />
        }
        @case ('variable') {
          <ss-tree-variable-row [node]="row.variable" [depth]="row.depth" />
        }
        @case ('more') {
          <button type="button" class="note more" [style.padding-left.px]="indentationWithoutAnArrow(row.depth)" (click)="tree.showMoreChildrenOf(row.node)">Show more, {{ row.hidden }} hidden</button>
        }
        @case ('loading') {
          <p class="note" [style.padding-left.px]="indentationWithoutAnArrow(row.depth)">Loading…</p>
        }
        @case ('empty') {
          <p class="note" [style.padding-left.px]="indentationWithoutAnArrow(row.depth)">Empty namespace</p>
        }
      }
    }
  `,
  styles: `
    .note { display: flex; align-items: center; width: 100%; height: 36px; margin: 0; border: 0; border-bottom: 1px solid var(--border-subtle); background: none; color: var(--text-faint); font-size: 0.8125rem; }
    .more { color: var(--accent); }
    .more:hover { background: var(--bg-elevated); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class VariableTreeComponent {
  readonly tree = inject(TreeStore);
  readonly indentationWithoutAnArrow = indentationWithoutAnArrow;
}
