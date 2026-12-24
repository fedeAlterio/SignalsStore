import { TestBed } from '@angular/core/testing';
import { TextListInputComponent } from './text-list-input.component';

describe('the input of a list of texts', () => {
  beforeEach(() => {
    HTMLElement.prototype.showPopover ??= () => undefined;
    HTMLElement.prototype.hidePopover ??= () => undefined;
    vi.useFakeTimers();
  });

  afterEach(() => vi.useRealTimers());

  const openedWith = async (suggestions: readonly string[]) => {
    const fixture = TestBed.createComponent(TextListInputComponent);
    fixture.componentRef.setInput('name', 'Depends on');
    fixture.componentRef.setInput('suggest', async () => suggestions);
    fixture.detectChanges();
    const field = (fixture.nativeElement as HTMLElement).querySelector('input')!;
    const write = async (text: string) => {
      field.value = text;
      field.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      await vi.advanceTimersByTimeAsync(300);
      fixture.detectChanges();
    };
    const press = (key: string) => field.dispatchEvent(new KeyboardEvent('keydown', { key }));
    const popup = (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>('.popup')!;
    popup.hidePopover = vi.fn();
    const tellTheToggle = (newState: string) => popup.dispatchEvent(Object.assign(new Event('toggle'), { newState }));
    return { input: fixture.componentInstance, field, write, press, popup, tellTheToggle };
  };

  it('adds the suggestion reached with the arrows', async () => {
    const { input, write, press, tellTheToggle } = await openedWith(['kitchen.humidity', 'kitchen.temperature']);
    await write('kit');
    tellTheToggle('open');

    press('ArrowDown');
    press('ArrowDown');
    press('Enter');

    expect(input.texts()).toEqual(['kitchen.temperature']);
  });

  it('adds what was written when no suggestion was reached', async () => {
    const { input, write, press } = await openedWith(['kitchen.temperature']);
    await write('kitchen');

    press('Enter');

    expect(input.texts()).toEqual(['kitchen']);
  });

  it('adds what was written when the suggestions were closed', async () => {
    const { input, write, press, tellTheToggle } = await openedWith(['kitchen.temperature']);
    await write('kitchen');
    tellTheToggle('open');
    press('ArrowDown');

    tellTheToggle('closed');
    press('Enter');

    expect(input.texts()).toEqual(['kitchen']);
  });

  it('stays open after the click that opened it and closes when the field is left', async () => {
    const { popup, field, tellTheToggle } = await openedWith(['kitchen.temperature']);

    field.dispatchEvent(new Event('focus'));
    field.click();

    expect(popup.getAttribute('popover')).toBe('manual');
    expect(popup.hidePopover).not.toHaveBeenCalled();

    tellTheToggle('open');
    field.dispatchEvent(new Event('blur'));

    expect(popup.hidePopover).toHaveBeenCalledOnce();
  });

  it('separates a pasted list', async () => {
    const { input, field, write } = await openedWith([]);
    await write('kitchen.temperature, kitchen.humidity,');

    field.dispatchEvent(new Event('blur'));

    expect(input.texts()).toEqual(['kitchen.temperature', 'kitchen.humidity']);
  });
});
