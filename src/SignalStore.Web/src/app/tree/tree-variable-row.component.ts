import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, inject, input } from '@angular/core';
import { withTheLiveValue } from '../search/page-of-variables';
import { ScreenPresence } from '../shared/screen-presence';
import { indentationWithoutAnArrow } from '../table/indentation';
import { VariableRowComponent } from '../table/variable-row.component';
import { LiveValuesStore } from './live-values-store';
import type { TreeVariable } from './tree-state';
import { VariableDetailsStore } from './variable-details-store';

@Component({
  selector: 'ss-tree-variable-row',
  imports: [VariableRowComponent],
  template: `<ss-variable-row [name]="name()" [path]="path()" [kind]="node().kind" [type]="node().type" [indentation]="indentation()" [variable]="variable()" />`,
  styles: ':host { display: block; }',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TreeVariableRowComponent {
  private readonly details = inject(VariableDetailsStore);
  private readonly liveValues = inject(LiveValuesStore);

  readonly node = input.required<TreeVariable>();
  readonly depth = input.required<number>();
  readonly indentation = computed(() => indentationWithoutAnArrow(this.depth()));
  readonly path = computed(() => this.node().path);
  readonly name = computed(() => this.path().split('.').at(-1) ?? '');
  readonly variable = computed(() => {
    const [details, live] = [this.details.detailsOf(this.node()), this.liveValues.valueOf(this.path())()];
    return details === undefined || live === undefined ? details : withTheLiveValue(details, live);
  });

  constructor() {
    const presence = inject(ScreenPresence);
    const row = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    effect((onCleanup) => {
      const path = this.path();
      const stopFollowing = presence.follow(row, (isOnScreen) => (isOnScreen ? this.liveValues.startToShow(path) : this.liveValues.stopToShow(path)));
      onCleanup(() => {
        stopFollowing();
        this.liveValues.stopToShow(path);
      });
    });
  }
}
