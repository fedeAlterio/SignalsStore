import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { PopupDirective } from './popup.directive';

@Component({
  selector: 'ss-menu',
  imports: [PopupDirective],
  template: `
    <button #anchor type="button" aria-haspopup="menu" [class]="buttonClass()" [attr.aria-label]="name()" [title]="name() ?? ''" (click)="menu.open()"><ng-content select="[menuLabel]" /></button>
    <div #menu="ssPopup" role="menu" [ssPopup]="anchor" (click)="menu.close()"><ng-content /></div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MenuComponent {
  readonly buttonClass = input('button');
  readonly name = input<string>();
}
