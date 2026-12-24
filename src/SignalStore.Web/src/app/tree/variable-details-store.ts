import { Injectable, computed, inject, linkedSignal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import type { SpaceClient, Variable } from '@signalstore/client';
import { EMPTY, Observable, Subject, defer, filter, map, merge, mergeMap, skip, switchMap, takeUntil } from 'rxjs';
import { Notifications } from '../notifications/notifications';
import { messageOf } from '../signal-store/message-of';
import { PageVisibility } from '../signal-store/page-visibility';
import { tryAgainLater } from '../signal-store/try-again-later';
import { SpacesStore } from '../spaces/spaces-store';
import { areTheSamePaths, type PathsOfASpace } from './paths-of-a-space';
import type { TreeVariable } from './tree-state';
import { TreeStore } from './tree-store';

@Injectable()
export class VariableDetailsStore {
  private readonly space = inject(SpacesStore).selected;
  private readonly tree = inject(TreeStore);
  private readonly notifications = inject(Notifications);
  private readonly spaceChanges = toObservable(this.space);
  private readonly pathsToReadAgain = new Subject<readonly string[]>();
  private readonly detailsByPath = linkedSignal<SpaceClient | undefined, ReadonlyMap<string, Variable>>({ source: this.space, computation: () => new Map() });
  private readonly shownVariables = computed(() => this.tree.rows().flatMap((row) => (row.kind === 'variable' ? [row.variable] : [])));
  private readonly unread = computed<PathsOfASpace>(
    () => ({ space: this.space(), paths: pathsOf(this.shownVariables().filter((variable) => this.detailsOf(variable) === undefined)) }),
    { equal: areTheSamePaths },
  );

  constructor() {
    const pageShownAgain = toObservable(inject(PageVisibility).isVisible).pipe(
      skip(1),
      filter((isVisible) => isVisible),
      map(() => pathsOf(this.shownVariables())),
    );
    const unreadVariables = toObservable(this.unread).pipe(switchMap((unread) => this.read(unread)));
    const oldVariables = merge(pageShownAgain, this.pathsToReadAgain).pipe(mergeMap((paths) => this.read({ space: this.space(), paths })));

    merge(unreadVariables, oldVariables)
      .pipe(takeUntilDestroyed())
      .subscribe((variables) => this.detailsByPath.update((details) => new Map([...details, ...variables.map((variable) => [variable.path, variable] as const)])));
  }

  detailsOf({ path, kind }: TreeVariable): Variable | undefined {
    const details = this.detailsByPath().get(path);
    return details?.definition.kind === kind ? details : undefined;
  }

  readAgain(path: string): void {
    this.pathsToReadAgain.next([path]);
  }

  private read({ space, paths }: PathsOfASpace): Observable<readonly Variable[]> {
    if (space === undefined || paths.length === 0) return EMPTY;
    return defer(() => space.readVariables(paths)).pipe(
      tryAgainLater((error) => this.notifications.tellAProblem(`Some variables could not be read: ${messageOf(error)}`)),
      takeUntil(this.spaceChanges.pipe(filter((current) => current !== space))),
    );
  }
}

function pathsOf(variables: readonly TreeVariable[]): readonly string[] {
  return variables.map(({ path }) => path);
}
