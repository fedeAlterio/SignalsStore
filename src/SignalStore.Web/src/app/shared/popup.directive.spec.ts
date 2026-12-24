import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PopupDirective } from './popup.directive';

@Component({
  imports: [PopupDirective],
  template: `
    <button #anchor type="button" (pointerdown)="popup.noticeThePressOfItsAnchor()" (click)="popup.toggle($event)">Filter</button>
    <div #popup="ssPopup" [ssPopup]="anchor"></div>
  `,
})
class ButtonWithAPopupComponent {}

describe('a popup opened and closed by its button', () => {
  const rendered = async () => {
    const fixture = TestBed.createComponent(ButtonWithAPopupComponent);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const [button, popup] = [element.querySelector('button')!, element.querySelector<HTMLElement>('.popup')!];
    const tellTheToggle = (newState: string) => popup.dispatchEvent(Object.assign(new Event('toggle'), { newState }));
    popup.showPopover = vi.fn(() => void tellTheToggle('open'));
    popup.hidePopover = vi.fn(() => void tellTheToggle('closed'));
    const press = () => button.dispatchEvent(new Event('pointerdown'));
    const click = (detail: number) => button.dispatchEvent(new MouseEvent('click', { detail }));
    return { popup, tellTheToggle, press, click };
  };

  it('stays closed when the press that closed it ends in a click', async () => {
    const { popup, tellTheToggle, press, click } = await rendered();
    press();
    click(1);
    expect(popup.showPopover).toHaveBeenCalledOnce();

    press();
    tellTheToggle('closed');
    click(1);

    expect(popup.showPopover).toHaveBeenCalledOnce();
  });

  it('opens and closes from the keyboard', async () => {
    const { popup, click } = await rendered();

    click(0);
    click(0);

    expect(popup.showPopover).toHaveBeenCalledOnce();
    expect(popup.hidePopover).toHaveBeenCalledOnce();
  });
});
