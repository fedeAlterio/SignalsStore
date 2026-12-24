import { Directive, computed, inject, input } from '@angular/core';
import { PageAddress } from './page-address';
import { areTheSamePlace, type Place } from './place';

@Directive({
  selector: 'a[ssPlaceLink]',
  host: { '[attr.href]': 'address.addressOf(place())', '[attr.aria-current]': "isShown() ? 'page' : null", '(click)': 'goToThePlace($event)' },
})
export class PlaceLinkDirective {
  readonly address = inject(PageAddress);
  readonly place = input.required<Place>({ alias: 'ssPlaceLink' });
  readonly isShortcut = input(false);
  readonly isShown = computed(() => !this.isShortcut() && areTheSamePlace(this.place(), this.address.place()));

  goToThePlace(click: MouseEvent): void {
    if (click.ctrlKey || click.metaKey || click.shiftKey || click.altKey) return;
    click.preventDefault();
    this.address.goTo(this.place());
  }
}
