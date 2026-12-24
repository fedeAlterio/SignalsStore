import { Injectable } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class ScreenPresence {
  private readonly listeners = new Map<Element, (isOnScreen: boolean) => void>();
  private readonly observer = new IntersectionObserver((entries) => entries.forEach(({ target, isIntersecting }) => this.listeners.get(target)?.(isIntersecting)));

  follow(element: Element, listener: (isOnScreen: boolean) => void): () => void {
    this.listeners.set(element, listener);
    this.observer.observe(element);
    return () => {
      this.observer.unobserve(element);
      this.listeners.delete(element);
    };
  }
}
