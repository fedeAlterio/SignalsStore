import { Injectable, computed, inject, signal, type Signal, type WritableSignal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import type { LiveValue, LiveValuesEvent } from '@signalstore/client';
import { EMPTY, debounceTime, distinctUntilChanged, scan, switchMap } from 'rxjs';
import { LiveStreams } from '../signal-store/live-streams';
import { PageVisibility } from '../signal-store/page-visibility';
import { SpacesStore } from '../spaces/spaces-store';
import { pathsToFollow, type PathsOfASpace } from './paths-of-a-space';

const maximumValuesInAStream = 500;
const pauseWhileScrolling = 100;
const nothing: PathsOfASpace = { space: undefined, paths: [] };

@Injectable()
export class LiveValuesStore {
  private readonly spaces = inject(SpacesStore);
  private readonly visibility = inject(PageVisibility);
  private readonly streams = inject(LiveStreams);
  private readonly pathsOnScreen = signal<ReadonlySet<string>>(new Set());
  private readonly shown = computed<PathsOfASpace>(() => ({ space: this.visibility.isVisible() ? this.spaces.selected() : undefined, paths: [...this.pathsOnScreen()] }));
  private readonly valuesOfTheSpace = computed(() => {
    this.spaces.selected();
    return new Map<string, WritableSignal<LiveValue | undefined>>();
  });

  constructor() {
    toObservable(this.shown)
      .pipe(
        debounceTime(pauseWhileScrolling),
        scan((followed, shown) => pathsToFollow(followed, shown, maximumValuesInAStream), nothing),
        distinctUntilChanged(),
        switchMap(({ space, paths }) => (space === undefined || paths.length === 0 ? EMPTY : this.streams.follow((options) => space.streamValues(paths, options)))),
        takeUntilDestroyed(),
      )
      .subscribe((event) => this.receive(event));
  }

  valueOf(path: string): Signal<LiveValue | undefined> {
    return this.writableValueOf(path);
  }

  startToShow(path: string): void {
    this.pathsOnScreen.update((paths) => new Set([...paths, path]));
  }

  stopToShow(path: string): void {
    if (this.pathsOnScreen().has(path)) this.pathsOnScreen.update((paths) => new Set([...paths].filter((other) => other !== path)));
  }

  private receive(event: LiveValuesEvent): void {
    event.variables.forEach((live) => this.writableValueOf(live.path).set(live));
    if (event.kind === 'changed') event.removed.forEach((path) => this.writableValueOf(path).set(undefined));
  }

  private writableValueOf(path: string): WritableSignal<LiveValue | undefined> {
    const values = this.valuesOfTheSpace();
    const value = values.get(path) ?? signal<LiveValue | undefined>(undefined);
    values.set(path, value);
    return value;
  }
}
