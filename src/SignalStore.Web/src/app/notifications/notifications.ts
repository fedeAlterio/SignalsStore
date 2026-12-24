import { Injectable, signal } from '@angular/core';

const timeOnScreen = 4_000;

export interface Notification {
  readonly text: string;
  readonly isAProblem: boolean;
}

@Injectable({ providedIn: 'root' })
export class Notifications {
  readonly shown = signal<readonly Notification[]>([]);

  tell(text: string): void {
    this.show({ text, isAProblem: false });
  }

  tellAProblem(text: string): void {
    this.show({ text, isAProblem: true });
  }

  tellAProblemUntilDismissed(text: string): void {
    this.showUntilDismissed({ text, isAProblem: true });
  }

  dismiss(notification: Notification): void {
    this.shown.update((shown) => shown.filter((other) => other !== notification));
  }

  private show(notification: Notification): void {
    this.showUntilDismissed(notification);
    setTimeout(() => this.dismiss(notification), timeOnScreen);
  }

  private showUntilDismissed(notification: Notification): void {
    this.shown.update((shown) => [...shown, notification]);
  }
}
