import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { numberFoundIn } from '../search/page-of-variables';
import { SearchStore } from '../search/search-store';
import { IconComponent } from '../shared/icon.component';
import { SearchFieldComponent } from '../shared/search-field.component';
import { VariableActions } from '../table/variable-actions';
import { KindAndTypeFilterComponent } from './kind-and-type-filter.component';

@Component({
  selector: 'ss-toolbar',
  imports: [IconComponent, KindAndTypeFilterComponent, SearchFieldComponent],
  template: `
    <ss-search-field name="Search variables and namespaces" [(text)]="search.text" />
    <ss-kind-and-type-filter [(kinds)]="search.kinds" [(types)]="search.types" />
    @if (search.isActive() && found() !== undefined) {
      <span class="muted count" role="status">{{ found() }} found</span>
    }
    <span class="buttons">
      <button type="button" class="button" (click)="actions.addANamespace()"><ss-icon name="namespace" />New namespace</button>
      <button type="button" class="button button--primary" (click)="actions.addAVariable()"><ss-icon name="add" />New variable</button>
    </span>
  `,
  styles: `
    :host { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; padding: 12px 16px; border-bottom: 1px solid var(--border); }
    .count { font-size: 0.8125rem; }
    .buttons { display: flex; flex-wrap: wrap; gap: 8px; margin-left: auto; }
    @container page (max-width: 560px) { .buttons { margin-left: 0; } }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ToolbarComponent {
  readonly search = inject(SearchStore);
  readonly found = computed(() => numberFoundIn(this.search.page()));
  readonly actions = inject(VariableActions);
}
