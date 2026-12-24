import { Directive, computed, inject, input, linkedSignal, signal, type Signal, type WritableSignal } from '@angular/core';
import { problemsInARejection } from '../code-editor/problems-in-a-rejection';
import { SpacesStore } from '../spaces/spaces-store';
import type { DefinitionReading } from './definition-drafts';
import { problemsOf } from './reading';
import { pathsSuggestedInAScript, pathsThatMatch } from './paths-that-match';

@Directive()
export abstract class DefinitionForm<TDraft> {
  private readonly space = inject(SpacesStore).selected;

  abstract readonly initialDraft: Signal<TDraft>;
  abstract readonly reading: Signal<DefinitionReading>;

  readonly showsTheRejection: Signal<boolean> = signal(false);
  readonly draft: WritableSignal<TDraft> = linkedSignal(() => this.initialDraft());
  readonly isUntouched = computed(() => JSON.stringify(this.draft()) === JSON.stringify(this.initialDraft()));
  readonly showsProblems = input(false);
  readonly rejection = input<string>();
  readonly problems = computed(() => (this.showsProblems() ? problemsOf(this.reading()) : {}));
  readonly codeProblems = computed(() => {
    const [source, rejection] = [this.problems().source, this.rejection()];
    return source === undefined ? problemsInARejection(rejection ?? '') : [{ message: source }];
  });

  readonly suggestPaths = (text: string): Promise<readonly string[]> => pathsThatMatch(this.space(), text);
  readonly suggestVariables = (text: string): Promise<readonly string[]> => pathsThatMatch(this.space(), text, pathsSuggestedInAScript);

  change(change: Partial<TDraft>): void {
    this.draft.update((draft) => ({ ...draft, ...change }));
  }
}
