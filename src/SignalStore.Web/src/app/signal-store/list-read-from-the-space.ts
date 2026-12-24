import { computed, inject, linkedSignal, signal, type Signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import type { SpaceClient } from '@signalstore/client';
import { EMPTY, defer, switchMap } from 'rxjs';
import { Notifications } from '../notifications/notifications';
import { SpacesStore } from '../spaces/spaces-store';
import { messageOf } from './message-of';
import { tryAgainLater } from './try-again-later';

type ListRead<TItem> = { readonly kind: 'waiting' } | { readonly kind: 'read'; readonly items: readonly TItem[] } | { readonly kind: 'failed'; readonly problem: string };

export interface ListReadFromTheSpace<TItem> {
  readonly current: Signal<ListRead<TItem>>;
  readonly readAgain: () => void;
}

export function listReadFromTheSpace<TItem>(whatIsRead: string, readTheList: (space: SpaceClient) => Promise<readonly TItem[]>): ListReadFromTheSpace<TItem> {
  const space = inject(SpacesStore).selected;
  const notifications = inject(Notifications);
  const readings = signal(0);
  const current = linkedSignal<string | undefined, ListRead<TItem>>({ source: () => space()?.name, computation: () => ({ kind: 'waiting' }) });

  const tellTheFailure = (error: unknown) => {
    const problem = `The ${whatIsRead} could not be read: ${messageOf(error)}`;
    notifications.tellAProblem(problem);
    if (current().kind !== 'read') current.set({ kind: 'failed', problem });
  };

  toObservable(computed(() => ({ space: space(), reading: readings() })))
    .pipe(
      switchMap(({ space, reading }) => (space === undefined || reading === 0 ? EMPTY : defer(() => readTheList(space)).pipe(tryAgainLater(tellTheFailure)))),
      takeUntilDestroyed(),
    )
    .subscribe((items) => current.set({ kind: 'read', items }));

  return { current: current.asReadonly(), readAgain: () => readings.update((count) => count + 1) };
}
