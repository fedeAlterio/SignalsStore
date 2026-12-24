import { inject, provideAppInitializer, provideBrowserGlobalErrorListeners, type ApplicationConfig } from '@angular/core';
import { SignalStoreConnection } from './signal-store/signal-store-connection';

export const appConfig: ApplicationConfig = {
  providers: [provideBrowserGlobalErrorListeners(), provideAppInitializer(() => inject(SignalStoreConnection).loadTheSettings())],
};
