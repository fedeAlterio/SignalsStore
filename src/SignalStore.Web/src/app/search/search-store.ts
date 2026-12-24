import { Injectable, computed, inject, linkedSignal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import type { SpaceClient, VariableKind, VariablesPageQuery, VariableTypeName } from '@signalstore/client';
import { EMPTY, debounceTime, switchMap } from 'rxjs';
import { LiveStreams } from '../signal-store/live-streams';
import { PageVisibility } from '../signal-store/page-visibility';
import { SpacesStore } from '../spaces/spaces-store';
import { numberOfPages, pageNotReceivedYet, withThePageEvent } from './page-of-variables';

export const rowsPerPage = 50;
const pauseWhileTyping = 250;

interface FollowedPage {
  readonly space: SpaceClient;
  readonly query: VariablesPageQuery;
}

@Injectable()
export class SearchStore {
  private readonly space = inject(SpacesStore).selected;
  private readonly visibility = inject(PageVisibility);
  private readonly streams = inject(LiveStreams);

  private readonly nameOfTheSpace = computed(() => this.space()?.name);

  readonly text = linkedSignal({ source: this.nameOfTheSpace, computation: () => '' });
  readonly kinds = linkedSignal<string | undefined, readonly VariableKind[]>({ source: this.nameOfTheSpace, computation: () => [] });
  readonly types = linkedSignal<string | undefined, readonly VariableTypeName[]>({ source: this.nameOfTheSpace, computation: () => [] });
  private readonly settledText = toSignal(toObservable(this.text).pipe(debounceTime(pauseWhileTyping)), { initialValue: '' });
  private readonly filters = computed(() => ({ space: this.space(), text: this.settledText().trim(), kinds: this.kinds(), types: this.types() }));

  readonly isActive = computed(() => this.filters().text !== '' || this.kinds().length > 0 || this.types().length > 0);
  readonly pageIndex = linkedSignal({ source: this.filters, computation: () => 0 });
  private readonly followed = computed<FollowedPage | undefined>(() => {
    const { space, text, kinds, types } = this.filters();
    return space === undefined || !this.isActive() ? undefined : { space, query: { text, kinds, types, order: 'path', skip: this.pageIndex() * rowsPerPage, take: rowsPerPage } };
  });
  readonly page = linkedSignal({ source: this.followed, computation: () => pageNotReceivedYet });

  constructor() {
    toObservable(computed(() => (this.visibility.isVisible() ? this.followed() : undefined)))
      .pipe(
        switchMap((followed) => (followed === undefined ? EMPTY : this.streams.follow((options) => followed.space.streamVariablesPage(followed.query, options)))),
        takeUntilDestroyed(),
      )
      .subscribe((event) => {
        this.page.update((page) => withThePageEvent(page, event));
        const pages = numberOfPages(this.page(), rowsPerPage);
        if (pages !== undefined) this.pageIndex.update((index) => Math.min(index, pages - 1));
      });
  }

  clear(): void {
    this.text.set('');
    this.kinds.set([]);
    this.types.set([]);
  }
}
