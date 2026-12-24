import { Injectable, computed, inject, signal } from '@angular/core';
import { SignalStoreRequestError, type StreamOptions } from '@signalstore/client';
import { Observable, defer, finalize, tap } from 'rxjs';
import { Notifications } from '../notifications/notifications';
import { SpacesStore } from '../spaces/spaces-store';
import { messageOf } from './message-of';
import { tryAgainLater } from './try-again-later';

const notFound = 404;

type OpenStream<TEvent> = (options: StreamOptions) => AsyncIterable<TEvent>;

@Injectable()
export class LiveStreams {
  private readonly spaces = inject(SpacesStore);
  private readonly notifications = inject(Notifications);
  private readonly lossCauses = signal<ReadonlyMap<object, unknown>>(new Map());

  readonly lossCause = computed(() => {
    const [cause] = this.lossCauses().values();
    return cause === undefined ? undefined : messageOf(cause);
  });

  follow<TEvent>(open: OpenStream<TEvent>): Observable<TEvent> {
    return defer(() => {
      const stream = {};
      return eventsOf(open, (cause) => this.rememberTheLoss(stream, cause)).pipe(
        tap({ next: () => this.forgetTheLoss(stream), error: (error: unknown) => this.noticeTheFailure(stream, error) }),
        tryAgainLater((error) => this.notifications.tellAProblem(messageOf(error))),
        finalize(() => this.forgetTheLoss(stream)),
      );
    });
  }

  private noticeTheFailure(stream: object, error: unknown): void {
    this.rememberTheLoss(stream, error);
    if (error instanceof SignalStoreRequestError && error.status === notFound) this.spaces.reload();
  }

  private rememberTheLoss(stream: object, cause: unknown): void {
    this.lossCauses.update((causes) => new Map(causes).set(stream, cause));
  }

  private forgetTheLoss(stream: object): void {
    if (this.lossCauses().has(stream)) this.lossCauses.update((causes) => new Map([...causes].filter(([other]) => other !== stream)));
  }
}

function eventsOf<TEvent>(open: OpenStream<TEvent>, onConnectionLost: (cause: Error) => void): Observable<TEvent> {
  return new Observable((observer) => {
    const abort = new AbortController();
    const deliverTheEvents = async () => {
      try {
        for await (const event of open({ signal: abort.signal, onConnectionLost })) observer.next(event);
        observer.complete();
      } catch (error) {
        observer.error(error);
      }
    };
    void deliverTheEvents();
    return () => abort.abort();
  });
}
