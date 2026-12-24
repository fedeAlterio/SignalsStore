import { Injectable, computed, signal } from '@angular/core';
import { SignalStoreClient } from '@signalstore/client';

const tokenKey = 'signalstore.accessToken';
const unauthorized = 401;

interface PageSettings {
  readonly apiPath: string;
}

@Injectable({ providedIn: 'root' })
export class SignalStoreConnection {
  private readonly settings = signal<PageSettings>({ apiPath: 'api' });
  private readonly accessToken = signal(sessionStorage.getItem(tokenKey) ?? undefined);

  readonly needsAnotherToken = signal(false);
  readonly client = computed(() => {
    const accessToken = this.accessToken();
    return new SignalStoreClient({
      address: new URL(this.settings().apiPath, document.baseURI).href,
      apiPath: '',
      fetch: this.fetchThatNoticesARefusedToken(accessToken),
      ...(accessToken === undefined ? {} : { accessToken }),
    });
  });

  async loadTheSettings(): Promise<void> {
    try {
      const response = await fetch('page-settings.json');
      if (response.ok) this.settings.set((await response.json()) as PageSettings);
    } catch (error) {
      console.error('The settings of the page could not be read: the default ones are used.', error);
    }
  }

  useTheToken(accessToken: string): void {
    sessionStorage.setItem(tokenKey, accessToken);
    this.accessToken.set(accessToken);
    this.needsAnotherToken.set(false);
  }

  private fetchThatNoticesARefusedToken(accessToken: string | undefined): typeof globalThis.fetch {
    return async (...request) => {
      const response = await fetch(...request);
      if (response.status === unauthorized && accessToken === this.accessToken()) this.needsAnotherToken.set(true);
      return response;
    };
  }
}
