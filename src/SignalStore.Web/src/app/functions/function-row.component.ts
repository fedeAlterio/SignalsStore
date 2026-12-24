import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import type { FunctionDefinition, SpaceFunction } from '@signalstore/client';
import { IconComponent } from '../shared/icon.component';
import { colorOfType } from '../values/color-of-type';
import { describeParameters } from '../values/describe-parameters';
import { describeType } from '../values/variable-types';

const uses: Readonly<Record<FunctionDefinition['kind'], string>> = { scalar: 'Called by scripts', computedBody: 'Script of computed variables', effectBody: 'Script of effects' };

@Component({
  selector: 'ss-function-row',
  imports: [IconComponent],
  template: `
    <div role="cell" class="cell name" [title]="signature()">{{ signature() }}</div>
    <div role="cell" class="cell">{{ use() }}</div>
    <div role="cell" class="cell" [style.color]="result()?.color" [title]="result()?.text ?? ''">{{ result()?.text }}</div>
    <div role="cell" class="buttons">
      <button type="button" class="icon-button" title="Edit body" [attr.aria-label]="'Edit ' + function().name" (click)="edit.emit()"><ss-icon name="code" /></button>
      <button type="button" class="icon-button icon-button--danger" title="Delete" [attr.aria-label]="'Delete ' + function().name" (click)="delete.emit()"><ss-icon name="delete" /></button>
    </div>
  `,
  styleUrls: ['../table/row.scss', '../table/script-row.scss'],
  host: { role: 'row' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FunctionRowComponent {
  readonly function = input.required<SpaceFunction>();
  readonly edit = output<void>();
  readonly delete = output<void>();
  readonly use = computed(() => uses[this.function().definition.kind]);
  readonly signature = computed(() => {
    const { name, definition } = this.function();
    return `${name}(${describeParameters(definition.parameters)})`;
  });
  readonly resultType = computed(() => {
    const { definition } = this.function();
    switch (definition.kind) {
      case 'scalar':
        return definition.returnType;
      case 'computedBody':
        return definition.resultType;
      case 'effectBody':
        return undefined;
    }
  });
  readonly result = computed(() => {
    const type = this.resultType();
    return type && { text: describeType(type), color: colorOfType[type.kind] };
  });
}
