import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { IconComponent } from '../shared/icon.component';
import { PageAddress } from './page-address';
import { allSpaces, placeInTheSpace, spaceViews } from './place';
import { PlaceLinkDirective } from './place-link.directive';

const storageKeyOfTheCollapsing = 'signalstore.isSideMenuCollapsed';

@Component({
  selector: 'ss-side-menu',
  imports: [IconComponent, PlaceLinkDirective],
  templateUrl: './side-menu.component.html',
  styleUrl: './side-menu.component.scss',
  host: { '[class.collapsed]': 'isCollapsed()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SideMenuComponent {
  private readonly place = inject(PageAddress).place;

  readonly allSpaces = allSpaces;
  readonly isCollapsed = signal(localStorage.getItem(storageKeyOfTheCollapsing) === 'true');
  readonly shownSpace = computed(() => {
    const place = this.place();
    return place.kind === 'space' ? place.name : undefined;
  });
  readonly linksOfTheSpace = computed(() => {
    const name = this.shownSpace();
    return name === undefined ? [] : spaceViews.map(({ view, label }) => ({ view, label, place: placeInTheSpace(name, view) }));
  });

  collapseOrExpand(): void {
    this.isCollapsed.update((isCollapsed) => !isCollapsed);
    localStorage.setItem(storageKeyOfTheCollapsing, String(this.isCollapsed()));
  }
}
