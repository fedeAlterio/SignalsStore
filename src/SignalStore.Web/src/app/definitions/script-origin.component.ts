import { ChangeDetectionStrategy, Component, computed, inject, input, model } from '@angular/core';
import { ChoiceMenuComponent } from '../shared/choice-menu.component';
import { FormRowComponent } from '../shared/form-row.component';
import { SegmentedControlComponent } from '../shared/segmented-control.component';
import { TextInputComponent } from '../shared/text-input.component';
import { describeParameters } from '../values/describe-parameters';
import type { DefinitionField, ScriptDraft } from './definition-drafts';
import { FunctionsStore } from '../functions/functions-store';
import type { Problems } from './reading';

const origins = [{ value: 'inline', label: 'Its own script' }, { value: 'function', label: 'A function' }] as const;

@Component({
  selector: 'ss-script-origin',
  imports: [ChoiceMenuComponent, FormRowComponent, SegmentedControlComponent, TextInputComponent],
  template: `
    <ss-form-row label="Script">
      <ss-segmented-control name="Script" [choices]="origins" [chosen]="draft().from" (chosenChange)="change({ from: $event })" />
    </ss-form-row>
    @if (draft().from === 'function') {
      <ss-form-row label="Function" [problem]="problems().function" [hint]="signature()">
        <div class="function">
          <ss-choice-menu name="Function" placeholder="Choose a function" [choices]="choices()" [chosen]="draft().functionName" (chosenChange)="change({ functionName: $event })" />
          <button type="button" class="button" [disabled]="chosen() === undefined" (click)="editTheBody()">Edit body</button>
        </div>
      </ss-form-row>
      <ss-form-row label="Arguments" [problem]="problems().arguments">
        <ss-text-input [isMonospaced]="true" [text]="draft().functionArguments" (textChange)="change({ functionArguments: $event })" />
      </ss-form-row>
    }
  `,
  styles: `
    .function { display: flex; gap: 8px; }
    ss-choice-menu { flex: 1; }
  `,
  host: { class: 'fields' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ScriptOriginComponent {
  private readonly functions = inject(FunctionsStore);

  readonly origins = origins;
  readonly kind = input.required<'computedBody' | 'effectBody'>();
  readonly problems = input.required<Problems<DefinitionField>>();
  readonly draft = model.required<ScriptDraft>();
  private readonly suitable = computed(() => this.functions.all().filter(({ definition }) => definition.kind === this.kind()));
  readonly choices = computed(() => this.suitable().map(({ name }) => ({ value: name, label: name })));
  readonly chosen = computed(() => this.suitable().find(({ name }) => name === this.draft().functionName));
  readonly signature = computed(() => {
    const parameters = this.chosen()?.definition.parameters;
    return parameters && `Parameters: ${describeParameters(parameters) || 'none'}`;
  });

  constructor() {
    this.functions.readAgain();
  }

  change(change: Partial<ScriptDraft>): void {
    this.draft.update((draft) => ({ ...draft, ...change }));
  }

  editTheBody(): void {
    const chosen = this.chosen();
    if (chosen !== undefined) void this.functions.openTheBodyOf(chosen.name);
  }
}
