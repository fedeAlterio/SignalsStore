import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ActionsViewComponent } from './actions/actions-view.component';
import { MeasurementUnits } from './definitions/measurement-units';
import { Deletions } from './dialogs/deletions';
import { DialogOutletComponent } from './dialogs/dialog-outlet.component';
import { OpenDialog } from './dialogs/open-dialog';
import { FunctionsStore } from './functions/functions-store';
import { FunctionsViewComponent } from './functions/functions-view.component';
import { PageAddress } from './navigation/page-address';
import { allSpaces } from './navigation/place';
import { PlaceLinkDirective } from './navigation/place-link.directive';
import { SideMenuComponent } from './navigation/side-menu.component';
import { NotificationsComponent } from './notifications/notifications.component';
import { SearchStore } from './search/search-store';
import { LiveStreams } from './signal-store/live-streams';
import { SpaceOptionsMenuComponent } from './spaces/space-options-menu.component';
import { SpacesStore } from './spaces/spaces-store';
import { SpacesViewComponent } from './spaces/spaces-view.component';
import { VariableActions } from './table/variable-actions';
import { LiveValuesStore } from './tree/live-values-store';
import { TreeStore } from './tree/tree-store';
import { VariableDetailsStore } from './tree/variable-details-store';
import { VariablesViewComponent } from './tree/variables-view.component';

@Component({
  selector: 'ss-root',
  imports: [ActionsViewComponent, DialogOutletComponent, FunctionsViewComponent, NotificationsComponent, PlaceLinkDirective, SideMenuComponent, SpaceOptionsMenuComponent, SpacesViewComponent, VariablesViewComponent],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss',
  providers: [SpacesStore, LiveStreams, SearchStore, TreeStore, VariableDetailsStore, LiveValuesStore, FunctionsStore, MeasurementUnits, OpenDialog, Deletions, VariableActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppComponent {
  readonly allSpaces = allSpaces;
  readonly place = inject(PageAddress).place;
  readonly spaces = inject(SpacesStore);
  readonly streams = inject(LiveStreams);
}
