import { ChangeDetectionStrategy, Component, afterRenderEffect, computed, input, linkedSignal, model, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { Observable, catchError, debounceTime, defer, of, switchMap } from 'rxjs';
import { IconComponent } from './icon.component';
import { PopupDirective } from './popup.directive';

const pauseBeforeSuggesting = 200;
const separators: readonly string[] = ['Enter', ',', ' '];
const separatorsInAText = /[\s,]+/;

export type SuggestTexts = (text: string) => Promise<readonly string[]>;

@Component({
  selector: 'ss-text-list-input',
  imports: [IconComponent, PopupDirective],
  template: `
    <div #box class="box" (click)="textInput.focus(); popup.open()">
      @for (text of texts(); track text) {
        <span class="chip">{{ text }}<button type="button" class="remove" [attr.aria-label]="'Remove ' + text" (click)="remove(text)"><ss-icon name="close" [size]="10" /></button></span>
      }
      <input #textInput type="text" autocomplete="off" [attr.aria-label]="name()" [placeholder]="texts().length === 0 ? placeholder() : ''" [value]="draft()" (input)="draft.set(textInput.value); popup.open()" (focus)="popup.open()" (blur)="addEachIn(draft()); popup.close()" (keydown)="editWithTheKeyboard($event)" />
    </div>
    <div #popup="ssPopup" [ssPopup]="box" [hasTheWidthOfItsAnchor]="true" [staysOpenOutside]="true" (mousedown)="$event.preventDefault()" [hidden]="newSuggestions().length === 0">
      @for (suggestion of newSuggestions(); track suggestion) {
        <button type="button" class="popup__item suggestion" tabindex="-1" [class.popup__item--active]="$index === activeIndex()" (click)="add(suggestion)">{{ suggestion }}</button>
      }
    </div>
  `,
  styles: `
    .box { display: flex; flex-wrap: wrap; align-items: center; gap: 4px; min-height: 32px; padding: 3px 6px; border: 1px solid var(--border-control); cursor: text; }
    .box:focus-within { border-color: var(--focus); box-shadow: 0 0 0 3px var(--focus-ring); }
    .chip { display: inline-flex; align-items: center; gap: 4px; max-width: 100%; height: 24px; padding: 0 4px 0 8px; background: var(--bg-active); font-family: var(--font-mono); font-size: 0.75rem; overflow: hidden; }
    .remove { display: grid; place-items: center; width: 16px; height: 16px; padding: 0; border: 0; background: none; color: var(--text-faint); }
    .remove:hover { color: var(--text); }
    input { flex: 1; min-width: 120px; height: 24px; padding: 0 4px; border: 0; background: transparent; font-family: var(--font-mono); font-size: 0.75rem; }
    input:focus-visible { box-shadow: none; }
    .suggestion { font-family: var(--font-mono); font-size: 0.75rem; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TextListInputComponent {
  private readonly suggestions = signal<readonly string[]>([]);

  private readonly popup = viewChild.required(PopupDirective);

  readonly name = input.required<string>();
  readonly placeholder = input('');
  readonly suggest = input.required<SuggestTexts>();
  readonly texts = model<readonly string[]>([]);
  readonly draft = signal('');
  readonly newSuggestions = computed(() => this.suggestions().filter((suggestion) => !this.texts().includes(suggestion)));

  readonly activeIndex = linkedSignal({ source: this.newSuggestions, computation: () => -1 });

  constructor() {
    afterRenderEffect(() => this.keepThePopupNextToItsAnchor());
    toObservable(this.draft)
      .pipe(
        debounceTime(pauseBeforeSuggesting),
        switchMap((draft) => defer(() => this.suggest()(draft)).pipe(catchError(withoutSuggestions))),
        takeUntilDestroyed(),
      )
      .subscribe((suggestions) => this.suggestions.set(suggestions));
  }

  add(text: string): void {
    if (!this.texts().includes(text)) this.texts.update((texts) => [...texts, text]);
    this.draft.set('');
  }

  addEachIn(text: string): void {
    text.split(separatorsInAText).filter((part) => part !== '').forEach((part) => this.add(part));
    this.draft.set('');
  }

  remove(text: string): void {
    this.texts.update((texts) => texts.filter((other) => other !== text));
  }

  editWithTheKeyboard(event: KeyboardEvent): void {
    const active = this.popup().isOpen() ? this.newSuggestions()[this.activeIndex()] : undefined;
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      this.popup().open();
      this.moveTheActiveSuggestionBy(event.key === 'ArrowDown' ? 1 : -1);
    } else if (event.key === 'Escape' && this.popup().isOpen() && this.newSuggestions().length > 0) {
      event.preventDefault();
      this.popup().close();
    } else if (event.key === 'Enter' && active !== undefined) {
      event.preventDefault();
      this.add(active);
    } else if (separators.includes(event.key) && this.draft().trim() !== '') {
      event.preventDefault();
      this.addEachIn(this.draft());
    } else if (event.key === 'Backspace' && this.draft() === '') {
      this.texts.update((texts) => texts.slice(0, -1));
    }
  }

  private keepThePopupNextToItsAnchor(): void {
    this.texts();
    if (this.newSuggestions().length > 0 && this.popup().isOpen()) this.popup().placeNextToItsAnchor();
  }

  private moveTheActiveSuggestionBy(step: number): void {
    this.activeIndex.update((index) => Math.max(-1, Math.min(index + step, this.newSuggestions().length - 1)));
  }
}

function withoutSuggestions(error: unknown): Observable<readonly string[]> {
  console.warn('No suggestions could be read.', error);
  return of([]);
}
