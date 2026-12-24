import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import type { VariableDefinition } from '@signalstore/client';
import type { Choice } from '../shared/choice-menu.component';
import { FormRowComponent } from '../shared/form-row.component';
import { SegmentedControlComponent } from '../shared/segmented-control.component';
import { TextInputComponent } from '../shared/text-input.component';
import { cronJobDraftOf, readCronJob, type CronJobDraft } from './definition-drafts';
import { DefinitionForm } from './definition-form';

const recoveries: readonly Choice<CronJobDraft['recovery']>[] = [{ value: 'skipMissed', label: 'Skip them' }, { value: 'fireLatestMissed', label: 'Fire the latest one' }];

@Component({
  selector: 'ss-cron-job-form',
  imports: [FormRowComponent, SegmentedControlComponent, TextInputComponent],
  template: `
    <ss-form-row label="Fires at" hint="Minute, hour, day, month, day of the week, in UTC." [problem]="problems().expression">
      <ss-text-input [isMonospaced]="true" [text]="draft().expression" (textChange)="change({ expression: $event })" />
    </ss-form-row>
    <ss-form-row label="Missed times" hint="What happens to the times that passed while the server was off.">
      <ss-segmented-control name="Missed times" [choices]="recoveries" [chosen]="draft().recovery" (chosenChange)="change({ recovery: $event })" />
    </ss-form-row>
  `,
  host: { class: 'fields' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CronJobFormComponent extends DefinitionForm<CronJobDraft> {
  readonly recoveries = recoveries;
  readonly initial = input<VariableDefinition>();
  readonly initialDraft = computed(() => cronJobDraftOf(this.initial()));
  readonly reading = computed(() => readCronJob(this.draft()));
}
