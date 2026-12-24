import { ChangeDetectionStrategy, Component, ElementRef, afterRenderEffect, inject, input, output } from '@angular/core';
import type { CodePosition, CodeProblem } from './code-editor-types';

@Component({
  selector: 'ss-code-problems',
  template: `
    <ul class="problems" role="alert">
      @for (problem of problems(); track $index) {
        <li>
          @if (problem.position; as position) {
            <button type="button" class="problem-line" (click)="reveal.emit(position)">
              <span class="position">{{ position.line }}:{{ position.column }}</span>
              <span class="message">{{ problem.message }}</span>
            </button>
          } @else {
            <p class="problem-line message">{{ problem.message }}</p>
          }
        </li>
      }
    </ul>
  `,
  styles: `
    .problems { max-height: 160px; margin: 0; padding: 0; border: 1px solid var(--danger); background: var(--danger-bg); list-style: none; overflow-y: auto; }
    .problem-line { display: flex; gap: 10px; width: 100%; margin: 0; padding: 6px 10px; border: 0; background: none; font-size: 0.75rem; text-align: left; }
    button.problem-line:hover { background: var(--bg-hover); }
    .position { flex: none; color: var(--danger); font-family: var(--font-mono); }
    .message { min-width: 0; white-space: pre-wrap; overflow-wrap: anywhere; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CodeProblemsComponent {
  readonly problems = input.required<readonly CodeProblem[]>();
  readonly reveal = output<CodePosition>();

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    afterRenderEffect(() => {
      if (this.problems().length > 0) element.scrollIntoView?.({ block: 'nearest' });
    });
  }
}
