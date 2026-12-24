import { DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { defer } from 'rxjs';
import { messageOf } from '../signal-store/message-of';

type SubmissionState = { readonly kind: 'idle' | 'running' } | { readonly kind: 'failed'; readonly problem: string };

export class Submission {
  private readonly destroyRef = inject(DestroyRef);
  private readonly state = signal<SubmissionState>({ kind: 'idle' });
  private readonly attempted = signal(false);

  readonly wasAttempted = this.attempted.asReadonly();
  readonly isRunning = computed(() => this.state().kind === 'running');
  readonly problem = computed(() => {
    const state = this.state();
    return state.kind === 'failed' ? state.problem : undefined;
  });

  onceAttempted<TProblem>(problem: TProblem): TProblem | undefined {
    return this.wasAttempted() ? problem : undefined;
  }

  attempt(): void {
    this.attempted.set(true);
  }

  run<TResult>(work: () => Promise<TResult>, whenDone: (result: TResult) => void): void {
    this.attempt();
    if (this.isRunning()) return;
    this.state.set({ kind: 'running' });
    defer(work)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => {
          this.state.set({ kind: 'idle' });
          whenDone(result);
        },
        error: (error: unknown) => this.state.set({ kind: 'failed', problem: messageOf(error) }),
      });
  }
}
