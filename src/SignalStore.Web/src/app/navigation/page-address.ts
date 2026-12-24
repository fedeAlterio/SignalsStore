import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { areTheSamePlace, placeInTheQuery, queryOf, type Place } from './place';

@Injectable({ providedIn: 'root' })
export class PageAddress {
  private readonly shownPlace = signal(placeInTheQuery(location.search), { equal: areTheSamePlace });

  readonly place = this.shownPlace.asReadonly();

  constructor() {
    const followTheBrowser = () => this.shownPlace.set(placeInTheQuery(location.search));
    window.addEventListener('popstate', followTheBrowser);
    inject(DestroyRef).onDestroy(() => window.removeEventListener('popstate', followTheBrowser));
  }

  goTo(place: Place): void {
    if (areTheSamePlace(place, this.place())) return;
    history.pushState(null, '', this.addressOf(place));
    this.shownPlace.set(place);
  }

  replaceWith(place: Place): void {
    history.replaceState(null, '', this.addressOf(place));
    this.shownPlace.set(place);
  }

  addressOf(place: Place): string {
    return `${location.pathname}${queryOf(place)}`;
  }
}
