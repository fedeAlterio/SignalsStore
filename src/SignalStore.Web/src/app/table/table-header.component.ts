import { ChangeDetectionStrategy, Component, ElementRef, afterNextRender, inject, input, signal } from '@angular/core';
import { gridTemplateOf, savedWidthsIn, widthsAfterMovingTheEdge } from './column-widths';

interface EdgeBeingMoved {
  readonly column: number;
  readonly startX: number;
  readonly startWidths: readonly number[];
}

const stepOfTheKeyboard = 16;

@Component({
  selector: 'ss-table-header',
  template: `
    @for (label of labels(); track label) {
      <span role="columnheader" class="column" [class.column--only-when-wide]="$index >= columnsShownWhenNarrow()">
        {{ label }}
        @if (!$last) {
          <span
            class="edge"
            role="separator"
            aria-orientation="vertical"
            tabindex="0"
            title="Drag to resize, double-click to reset"
            [attr.aria-label]="'Resize ' + label"
            [class.edge--moving]="moving()?.column === $index"
            (pointerdown)="startMoving($event, $index)"
            (pointermove)="move($event)"
            (pointerup)="stopMoving()"
            (pointercancel)="stopMoving()"
            (dblclick)="reset()"
            (keydown.arrowLeft)="moveWithTheKeyboard($event, $index, -1)"
            (keydown.arrowRight)="moveWithTheKeyboard($event, $index, 1)"
          ></span>
        }
      </span>
    }
    <span class="column"></span>
  `,
  styleUrl: './table-header.component.scss',
  host: { role: 'row' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TableHeaderComponent {
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  readonly table = input.required<string>();
  readonly labels = input.required<readonly string[]>();
  readonly columnsShownWhenNarrow = input.required<number>();
  readonly moving = signal<EdgeBeingMoved | undefined>(undefined);

  constructor() {
    afterNextRender(() => this.show(savedWidthsIn(localStorage.getItem(this.storageKey()), this.labels().length + 1)));
  }

  startMoving(event: PointerEvent, column: number): void {
    event.preventDefault();
    (event.target as HTMLElement).setPointerCapture(event.pointerId);
    this.moving.set({ column, startX: event.clientX, startWidths: this.widthsOnScreen() });
  }

  move(event: PointerEvent): void {
    const moving = this.moving();
    if (moving !== undefined) this.resizeTo(widthsAfterMovingTheEdge(moving.startWidths, moving.column, event.clientX - moving.startX));
  }

  stopMoving(): void {
    this.moving.set(undefined);
  }

  moveWithTheKeyboard(event: Event, column: number, direction: number): void {
    event.preventDefault();
    this.resizeTo(widthsAfterMovingTheEdge(this.widthsOnScreen(), column, direction * stepOfTheKeyboard));
  }

  reset(): void {
    localStorage.removeItem(this.storageKey());
    this.show(undefined);
  }

  private resizeTo(widths: readonly number[]): void {
    localStorage.setItem(this.storageKey(), JSON.stringify(widths));
    this.show(widths);
  }

  private show(widths: readonly number[] | undefined): void {
    this.element.parentElement?.style.setProperty('--resized-columns', widths === undefined ? '' : gridTemplateOf(widths));
  }

  private widthsOnScreen(): readonly number[] {
    return [...this.element.querySelectorAll('.column')].map((column) => column.getBoundingClientRect().width);
  }

  private storageKey(): string {
    return `signalstore.columnWidths.${this.table()}`;
  }
}
