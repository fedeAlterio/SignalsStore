import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import type { Action } from '@signalstore/client';
import { IconComponent } from '../shared/icon.component';

@Component({
  selector: 'ss-action-row',
  imports: [IconComponent],
  template: `
    <div role="cell" class="cell name" [title]="signature()">{{ signature() }}</div>
    <div role="cell" class="cell" [title]="writes()">{{ writes() }}</div>
    <div role="cell" class="cell" [title]="condition()">{{ condition() }}</div>
    <div role="cell" class="buttons">
      <button type="button" class="icon-button" title="Run" [attr.aria-label]="'Run ' + action().name" (click)="run.emit()"><ss-icon name="run" /></button>
      <button type="button" class="icon-button" title="Edit" [attr.aria-label]="'Edit ' + action().name" (click)="edit.emit()"><ss-icon name="code" /></button>
      <button type="button" class="icon-button icon-button--danger" title="Delete" [attr.aria-label]="'Delete ' + action().name" (click)="delete.emit()"><ss-icon name="delete" /></button>
    </div>
  `,
  styleUrls: ['../table/row.scss', '../table/script-row.scss'],
  host: { role: 'row' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ActionRowComponent {
  readonly action = input.required<Action>();
  readonly run = output<void>();
  readonly edit = output<void>();
  readonly delete = output<void>();
  readonly signature = computed(() => {
    const { name, definition } = this.action();
    return `${name}(${(definition.parameters ?? []).map((parameter) => `${parameter.name}: ${parameter.type}`).join(', ')})`;
  });
  readonly writes = computed(() => this.action().writes.join(', '));
  readonly condition = computed(() => this.action().definition.guard?.condition ?? 'Always');
}
