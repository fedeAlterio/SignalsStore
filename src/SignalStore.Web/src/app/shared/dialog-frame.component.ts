import { ChangeDetectionStrategy, Component, ElementRef, afterNextRender, input, output, signal, viewChild } from '@angular/core';
import { IconComponent } from './icon.component';

@Component({
  selector: 'ss-dialog-frame',
  imports: [IconComponent],
  template: `
    <dialog #dialog class="dialog" [style.width.px]="width()" [attr.aria-label]="heading()" (cancel)="answerEscape($event)" (close)="comeBackIfTheBrowserClosedIt()">
      <form class="dialog__form" novalidate (submit)="$event.preventDefault(); confirm.emit()">
        <header class="dialog__head">
          <h2 class="dialog__title">{{ heading() }}</h2>
          <span class="dialog__subtitle">{{ subtitle() }}</span>
          <button type="button" class="icon-button" aria-label="Close" (click)="close()"><ss-icon name="close" /></button>
        </header>
        <div #body class="dialog__body"><ng-content /></div>
        @if (problem(); as problem) {
          <p class="dialog__problem problem" role="alert">{{ problem }}</p>
        }
        @if (success(); as success) {
          <p class="dialog__success" role="status">{{ success }}</p>
        }
        @if (isAskingToDiscard()) {
          <div class="dialog__footer" role="alert">
            <span class="dialog__question">Discard what you wrote?</span>
            <button type="button" class="button" (click)="isAskingToDiscard.set(false)">Keep editing</button>
            <button type="button" class="button button--danger" (click)="closed.emit()">Discard</button>
          </div>
        }
        <footer class="dialog__footer" [hidden]="isAskingToDiscard()">
          <ng-content select="[dialogFooter]" />
          <button #closeButton type="button" class="button" (click)="close()">{{ isOnlyToRead() ? 'Close' : 'Cancel' }}</button>
          @if (!isOnlyToRead()) {
            <button type="submit" class="button" [class.button--primary]="!isDangerous()" [class.button--danger]="isDangerous()" [disabled]="isBusy()">{{ confirmLabel() }}</button>
          }
        </footer>
      </form>
    </dialog>
  `,
  styleUrl: './dialog-frame.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DialogFrameComponent {
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  private readonly body = viewChild.required<ElementRef<HTMLElement>>('body');
  private readonly closeButton = viewChild.required<ElementRef<HTMLButtonElement>>('closeButton');

  readonly heading = input.required<string>();
  readonly subtitle = input('');
  readonly width = input(520);
  readonly confirmLabel = input('Save');
  readonly isOnlyToRead = input(false);
  readonly isDangerous = input(false);
  readonly isBusy = input(false);
  readonly problem = input<string>();
  readonly success = input<string>();
  readonly hasChanges = input(false);
  readonly confirm = output<void>();
  readonly closed = output<void>();
  readonly isAskingToDiscard = signal(false);

  constructor() {
    afterNextRender(() => {
      this.dialog().nativeElement.showModal();
      if (this.isOnlyToRead()) this.closeButton().nativeElement.focus();
      else this.focusTheFirstField();
    });
  }

  close(): void {
    if (this.hasChanges()) this.isAskingToDiscard.set(true);
    else this.closed.emit();
  }

  answerEscape(event: Event): void {
    if (event.target !== this.dialog().nativeElement) return;
    event.preventDefault();
    if (this.isAskingToDiscard()) this.isAskingToDiscard.set(false);
    else this.close();
  }

  comeBackIfTheBrowserClosedIt(): void {
    if (this.hasChanges()) this.dialog().nativeElement.showModal();
    this.close();
  }

  private focusTheFirstField(): void {
    this.body().nativeElement.querySelector<HTMLElement>('input:not(:disabled), textarea:not(:disabled), button:not(:disabled)')?.focus();
  }
}
