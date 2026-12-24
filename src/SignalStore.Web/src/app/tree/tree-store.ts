import { Injectable, computed, inject, linkedSignal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import type { SpaceClient } from '@signalstore/client';
import { EMPTY, switchMap } from 'rxjs';
import { Notifications } from '../notifications/notifications';
import { LiveStreams } from '../signal-store/live-streams';
import { PageVisibility } from '../signal-store/page-visibility';
import { SpacesStore } from '../spaces/spaces-store';
import { areTheSamePaths, type PathsOfASpace } from './paths-of-a-space';
import { emptyTree, followedNamespacesOf, maximumOpenNamespaces, openNamespacesOf, rowsOf, withMoreChildrenOf, withTheEvent, withTheNamespaceOpen, withTheNamespaceToggled, type TreeState } from './tree-state';

@Injectable()
export class TreeStore {
  private readonly spaces = inject(SpacesStore);
  private readonly visibility = inject(PageVisibility);
  private readonly notifications = inject(Notifications);
  private readonly streams = inject(LiveStreams);
  private readonly state = linkedSignal<SpaceClient | undefined, TreeState>({ source: this.spaces.selected, computation: () => emptyTree });
  private readonly followedNamespaces = computed<PathsOfASpace>(() => ({ space: this.visibility.isVisible() ? this.spaces.selected() : undefined, paths: followedNamespacesOf(this.state()) }), { equal: areTheSamePaths });

  readonly revealed = linkedSignal<SpaceClient | undefined, string | undefined>({ source: this.spaces.selected, computation: () => undefined });
  readonly rows = computed(() => rowsOf(this.state()));
  readonly isLoading = computed(() => this.state().root === undefined);

  constructor() {
    toObservable(this.followedNamespaces)
      .pipe(
        switchMap(({ space, paths }) => (space === undefined ? EMPTY : this.streams.follow((options) => space.streamChildrenOfNodes({ includesTheRoot: true, namespaces: paths }, options)))),
        takeUntilDestroyed(),
      )
      .subscribe((event) => this.state.update((state) => withTheEvent(state, event)));
  }

  toggle(namespacePath: string): void {
    this.changeWithinTheLimit(withTheNamespaceToggled(this.state(), namespacePath));
  }

  showWhatIsIn(namespacePath: string): void {
    this.changeWithinTheLimit(withTheNamespaceOpen(this.state(), namespacePath));
  }

  reveal(namespacePath: string): void {
    if (this.changeWithinTheLimit(withTheNamespaceOpen(this.state(), namespacePath))) this.revealed.set(namespacePath);
  }

  showMoreChildrenOf(node: string | undefined): void {
    this.state.update((state) => withMoreChildrenOf(state, node));
  }

  private changeWithinTheLimit(changed: TreeState): boolean {
    if (openNamespacesOf(changed).length > maximumOpenNamespaces) {
      this.notifications.tellAProblem(`At most ${maximumOpenNamespaces} namespaces can be open at once: close some of them first.`);
      return false;
    }

    this.state.set(changed);
    return true;
  }
}
