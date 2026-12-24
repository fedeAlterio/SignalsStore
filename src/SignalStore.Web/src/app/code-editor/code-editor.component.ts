import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, afterNextRender, computed, effect, inject, input, model, signal, viewChild } from '@angular/core';
import { IconComponent } from '../shared/icon.component';
import type { CodeLanguage, CodePosition, CodeProblem, SuggestVariables } from './code-editor-types';
import { CodeProblemsComponent } from './code-problems.component';
import type { MonacoCodeEditor } from './monaco/monaco-code-editor';
import { createMonacoCodeEditor } from './monaco/monaco-loader';

const lineHeight = 20;
const verticalPadding = 16;

@Component({
  selector: 'ss-code-editor',
  imports: [CodeProblemsComponent, IconComponent],
  template: `
    <div class="head">
      <span class="name">{{ name() }}</span>
      <button type="button" class="icon-button" [title]="isFullScreen() ? 'Exit full screen (Esc)' : 'Full screen'" [attr.aria-label]="isFullScreen() ? 'Exit full screen' : 'Full screen'" [attr.aria-pressed]="isFullScreen()" (click)="toggleTheFullScreen()">
        <ss-icon name="fullScreen" />
      </button>
    </div>
    <div #host class="editor" [style.height.px]="isFullScreen() ? null : height()"></div>
    @if (problems().length > 0) {
      <ss-code-problems [problems]="problems()" (reveal)="reveal($event)" />
    }
    @if (hasFailedToLoad()) {
      <p class="problem" role="alert">The code editor could not be loaded. Reload the page to try again.</p>
    }
  `,
  styleUrl: './code-editor.component.scss',
  host: { '[class.full-screen]': 'isFullScreen()', '(keydown.escape)': 'keepEscapeInside($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CodeEditorComponent {
  private readonly host = viewChild.required<ElementRef<HTMLElement>>('host');
  private readonly editor = signal<MonacoCodeEditor | undefined>(undefined);
  private isDestroyed = false;

  readonly name = input.required<string>();
  readonly language = input<CodeLanguage>('csharp');
  readonly lines = input(8);
  readonly isReadOnly = input(false);
  readonly problems = input<readonly CodeProblem[]>([]);
  readonly suggestVariables = input<SuggestVariables>();
  readonly code = model('');
  readonly isFullScreen = signal(false);
  readonly hasFailedToLoad = signal(false);
  readonly height = computed(() => this.lines() * lineHeight + verticalPadding);

  constructor() {
    inject(DestroyRef).onDestroy(() => this.dispose());
    afterNextRender(() => void this.load());
    effect(() => this.editor()?.showValue(this.code()));
    effect(() => this.editor()?.setReadOnly(this.isReadOnly()));
    effect(() => this.editor()?.showProblems(this.problems()));
  }

  reveal(position: CodePosition): void {
    this.editor()?.revealPosition(position);
  }

  toggleTheFullScreen(): void {
    this.isFullScreen.update((isFullScreen) => !isFullScreen);
    this.editor()?.focus();
  }

  keepEscapeInside(event: Event): void {
    if (this.isReadOnly() && !this.isFullScreen()) return;
    event.preventDefault();
    if (this.isFullScreen()) this.toggleTheFullScreen();
  }

  private async load(): Promise<void> {
    try {
      const settings = { value: this.code(), ariaLabel: this.name(), readOnly: this.isReadOnly(), language: this.language(), suggestVariables: this.suggestVariables() };
      const editor = await createMonacoCodeEditor(this.host().nativeElement, settings, (code) => this.code.set(code));
      if (this.isDestroyed) editor.dispose();
      else this.editor.set(editor);
    } catch (error) {
      console.error('The code editor could not be loaded.', error);
      this.hasFailedToLoad.set(true);
    }
  }

  private dispose(): void {
    this.isDestroyed = true;
    this.editor()?.dispose();
  }
}
