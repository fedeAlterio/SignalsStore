import { TestBed } from '@angular/core/testing';
import type { JsonValue, Variable } from '@signalstore/client';
import { WholeValueDialogComponent } from './whole-value-dialog.component';
import { letDialogsOpenInTests } from '../shared/dialogs-that-open-in-tests';

const mood: Variable = {
  path: 'livingRoom.mood',
  value: 'day',
  valueChangedAt: '2026-12-22T08:00:00Z',
  definition: { kind: 'plain', type: { kind: 'string' } },
  description: '',
  tags: [],
  createdAt: '2026-12-22T08:00:00Z',
  reads: [],
  writes: [],
  definitionChangedAt: '2026-12-22T08:00:00Z',
};

describe('the dialog of a whole value', () => {
  beforeEach(letDialogsOpenInTests);

  const openedOn = async (variable: Variable) => {
    const fixture = TestBed.createComponent(WholeValueDialogComponent);
    fixture.componentRef.setInput('variable', variable);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const button = (label: string) => [...element.querySelectorAll('button')].find((one) => one.textContent?.trim() === label);
    return { component: fixture.componentInstance, element, button };
  };

  it('shows a long text without shortening it', async () => {
    const longText = 'warm '.repeat(200);

    const { element } = await openedOn({ ...mood, value: longText });

    expect(element.querySelector('.whole-text')?.textContent).toBe(longText);
  });

  it.each<[JsonValue, boolean]>([[{ sky: 'sunny' }, true], [['milk', 'bread'], true], ['day', false], [20.5, false], [null, false]])('shows %j in the code editor: %s', async (value, isInTheEditor) => {
    const { element } = await openedOn({ ...mood, value });

    expect(element.querySelector('ss-code-editor') !== null).toBe(isInTheEditor);
  });

  it('shows why a variable has no value', async () => {
    const { element } = await openedOn({ ...mood, error: 'The script failed.' });

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('The script failed.');
    expect(element.querySelector('.dialog__body')?.textContent).not.toContain('day');
  });

  it('offers to write only the value of a plain variable', async () => {
    const plain = await openedOn(mood);
    const written = vi.fn();
    plain.component.write.subscribe(written);
    plain.button('Write value')!.click();
    expect(written).toHaveBeenCalledOnce();

    const computed = await openedOn({ ...mood, definition: { kind: 'effect', script: { kind: 'inline', source: '', dependsOn: [] } } as unknown as Variable['definition'] });
    expect(computed.button('Write value')).toBeUndefined();
  });

  it('lets Escape reach the dialog from the code editor', async () => {
    const { element } = await openedOn({ ...mood, value: { sky: 'sunny' } });
    const escape = new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true });

    element.querySelector('ss-code-editor .icon-button')!.dispatchEvent(escape);

    expect(escape.defaultPrevented).toBe(false);
  });

  it('only closes, with nothing to confirm', async () => {
    const { component, element, button } = await openedOn(mood);
    const closed = vi.fn();
    component.closed.subscribe(closed);

    expect(element.querySelector('button[type="submit"]')).toBeNull();
    button('Close')!.click();

    expect(closed).toHaveBeenCalledOnce();
  });
});
