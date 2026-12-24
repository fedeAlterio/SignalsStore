import { Injectable, computed, inject, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import type { Space } from '@signalstore/client';
import { catchError, combineLatest, defer, map, of, switchMap } from 'rxjs';
import { messageOf } from '../signal-store/message-of';
import { SignalStoreConnection } from '../signal-store/signal-store-connection';
import { PageAddress } from '../navigation/page-address';
import { allSpaces, placeInTheSpace } from '../navigation/place';

export type SpacesLoad = { readonly kind: 'loading' } | { readonly kind: 'loaded'; readonly spaces: readonly Space[] } | { readonly kind: 'failed'; readonly problem: string };

@Injectable()
export class SpacesStore {
  private readonly address = inject(PageAddress);
  private readonly connection = inject(SignalStoreConnection);
  private readonly reloads = signal(0);

  readonly load = signal<SpacesLoad>({ kind: 'loading' });
  readonly known = linkedSignal<SpacesLoad, readonly Space[]>({
    source: this.load,
    computation: (load, previous) => (load.kind === 'loaded' ? load.spaces : (previous?.value ?? [])),
  });
  private readonly selectedName = computed(() => {
    const place = this.address.place();
    return place.kind === 'space' ? place.name : undefined;
  });
  private readonly isSelectedKnown = computed(() => this.known().some(({ name }) => name === this.selectedName()));
  readonly missingName = computed(() => {
    const name = this.selectedName();
    return this.load().kind === 'loaded' && !this.isSelectedKnown() ? name : undefined;
  });
  readonly selected = computed(() => {
    const name = this.selectedName();
    return name === undefined || !this.isSelectedKnown() ? undefined : this.connection.client().space(name);
  });

  constructor() {
    combineLatest([toObservable(this.connection.client), toObservable(this.reloads)])
      .pipe(
        switchMap(([client]) =>
          defer(() => client.listSpaces()).pipe(
            map((spaces): SpacesLoad => ({ kind: 'loaded', spaces })),
            catchError((error: unknown) => of<SpacesLoad>({ kind: 'failed', problem: messageOf(error) })),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((load) => this.load.set(load));
  }

  showTheNewSpace(name: string): void {
    this.address.goTo(placeInTheSpace(name));
    this.reload();
  }

  leaveTheDeletedSpace(name: string): void {
    this.known.update((spaces) => spaces.filter((other) => other.name !== name));
    if (this.selectedName() === name) this.address.replaceWith(allSpaces);
    this.reload();
  }

  reload(): void {
    this.load.set({ kind: 'loading' });
    this.reloads.update((count) => count + 1);
  }
}
