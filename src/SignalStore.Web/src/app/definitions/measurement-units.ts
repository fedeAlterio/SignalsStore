import { Injectable, computed, inject } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { defer, switchMap } from 'rxjs';
import { SignalStoreConnection } from '../signal-store/signal-store-connection';
import { tryAgainLater } from '../signal-store/try-again-later';
import { unitChoicesOf } from './unit-choices';

@Injectable()
export class MeasurementUnits {
  private readonly units = toSignal(
    toObservable(inject(SignalStoreConnection).client).pipe(
      switchMap((client) => defer(() => client.listUnits()).pipe(tryAgainLater((error) => console.error('The units could not be read.', error)))),
    ),
    { initialValue: [] },
  );

  readonly choices = computed(() => unitChoicesOf(this.units()));
}
