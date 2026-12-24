import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Notifications } from './notifications';

@Component({
  selector: 'ss-notifications',
  template: `
    @for (notification of notifications.shown(); track notification) {
      <button type="button" class="notification" [class.notification--problem]="notification.isAProblem" [attr.role]="notification.isAProblem ? 'alert' : 'status'" title="Dismiss" (click)="notifications.dismiss(notification)">{{ notification.text }}</button>
    }
  `,
  styles: `
    :host { position: fixed; right: 16px; bottom: 16px; z-index: 50; display: flex; flex-direction: column; align-items: flex-end; gap: 8px; }
    .notification { max-width: min(420px, calc(100vw - 32px)); padding: 10px 14px; border: 1px solid var(--border); background: var(--bg-elevated); box-shadow: var(--shadow); font-size: 0.8125rem; text-align: left; overflow-wrap: anywhere; }
    .notification--problem { border-color: var(--danger); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificationsComponent {
  readonly notifications = inject(Notifications);
}
