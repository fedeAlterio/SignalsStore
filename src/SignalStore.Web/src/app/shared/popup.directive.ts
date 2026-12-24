import { Directive, ElementRef, inject, input, output, signal } from '@angular/core';

const distanceFromTheAnchor = 4;
const distanceFromTheEdge = 12;
const smallestHeight = 160;

@Directive({
  selector: '[ssPopup]',
  exportAs: 'ssPopup',
  host: { '[attr.popover]': "staysOpenOutside() ? 'manual' : 'auto'", class: 'popup', '(toggle)': 'noticeTheToggle($event)' },
})
export class PopupDirective {
  private readonly popup = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  readonly anchor = input.required<HTMLElement>({ alias: 'ssPopup' });
  readonly hasTheWidthOfItsAnchor = input(false);
  readonly staysOpenOutside = input(false);
  readonly tallest = input(360);
  readonly opened = output<void>();
  readonly isOpen = signal(false);
  private wasOpenWhenItsAnchorWasPressed = false;

  open(): void {
    if (!this.isOpen()) this.popup.showPopover({ source: this.anchor() });
    this.placeNextToItsAnchor();
  }

  noticeThePressOfItsAnchor(): void {
    this.wasOpenWhenItsAnchorWasPressed = this.isOpen();
  }

  toggle(click: MouseEvent): void {
    const comesFromTheKeyboard = click.detail === 0;
    const wasOpen = comesFromTheKeyboard ? this.isOpen() : this.wasOpenWhenItsAnchorWasPressed;
    if (wasOpen) this.close();
    else this.open();
  }

  close(): void {
    if (this.isOpen()) this.popup.hidePopover();
  }

  placeNextToItsAnchor(): void {
    const anchor = this.anchor().getBoundingClientRect();
    const { style } = this.popup;
    style.minWidth = `${this.hasTheWidthOfItsAnchor() ? anchor.width : 0}px`;
    const spaceBelow = innerHeight - anchor.bottom - distanceFromTheAnchor - distanceFromTheEdge;
    const spaceAbove = anchor.top - distanceFromTheAnchor - distanceFromTheEdge;
    const opensBelow = spaceBelow >= Math.min(smallestHeight, this.popup.scrollHeight) || spaceBelow >= spaceAbove;
    style.maxHeight = `${Math.min(this.tallest(), opensBelow ? spaceBelow : spaceAbove)}px`;
    style.top = opensBelow ? `${anchor.bottom + distanceFromTheAnchor}px` : 'auto';
    style.bottom = opensBelow ? 'auto' : `${innerHeight - anchor.top + distanceFromTheAnchor}px`;
    style.left = `${Math.max(distanceFromTheEdge, Math.min(anchor.left, innerWidth - this.popup.offsetWidth - distanceFromTheEdge))}px`;
  }

  noticeTheToggle(event: Event): void {
    this.isOpen.set((event as ToggleEvent).newState === 'open');
    if (this.isOpen()) this.opened.emit();
  }
}
