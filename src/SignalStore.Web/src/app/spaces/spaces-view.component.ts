import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { OpenDialog } from '../dialogs/open-dialog';
import { IconComponent } from '../shared/icon.component';
import { SearchFieldComponent } from '../shared/search-field.component';
import { SpaceCardComponent } from './space-card.component';
import { SpacesStore } from './spaces-store';
import { spacesWithText } from './spaces-with-text';

@Component({
  selector: 'ss-spaces-view',
  imports: [IconComponent, SearchFieldComponent, SpaceCardComponent],
  templateUrl: './spaces-view.component.html',
  styleUrl: './spaces-view.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SpacesViewComponent {
  private readonly dialog = inject(OpenDialog);

  readonly spaces = inject(SpacesStore);
  readonly text = signal('');
  readonly found = computed(() => spacesWithText(this.spaces.known(), this.text()));

  constructor() {
    if (this.spaces.load().kind !== 'loading') this.spaces.reload();
  }

  addASpace(): void {
    this.dialog.show({ kind: 'newSpace' });
  }
}
