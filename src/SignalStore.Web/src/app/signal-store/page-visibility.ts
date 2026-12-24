import { DOCUMENT, Injectable, inject, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class PageVisibility {
  private readonly document = inject(DOCUMENT);
  private readonly visible = signal(!this.document.hidden);

  readonly isVisible = this.visible.asReadonly();

  constructor() {
    this.document.addEventListener('visibilitychange', () => this.visible.set(!this.document.hidden));
  }
}
