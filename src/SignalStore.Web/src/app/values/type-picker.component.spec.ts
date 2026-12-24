import { TestBed } from '@angular/core/testing';
import type { VariableTypeName } from '@signalstore/client';
import { TypePickerComponent } from './type-picker.component';

describe('the picker of a type', () => {
  const openedOn = async (names: readonly VariableTypeName[], chosen: VariableTypeName, chosenLabel?: string) => {
    const fixture = TestBed.createComponent(TypePickerComponent);
    fixture.componentRef.setInput('name', 'Type');
    fixture.componentRef.setInput('names', names);
    fixture.componentRef.setInput('chosen', chosen);
    fixture.componentRef.setInput('chosenLabel', chosenLabel);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const pills = [...element.querySelectorAll<HTMLButtonElement>('ss-pill-group button')];
    const picked = vi.fn();
    fixture.componentInstance.chosenChange.subscribe(picked);
    return { element, pills, picked, pill: (label: string) => pills.find((pill) => pill.textContent?.trim() === label)! };
  };

  it('groups only the types it can give, by family', async () => {
    const { element, pills } = await openedOn(['float', 'integer', 'json'], 'float');

    expect([...element.querySelectorAll('ss-pill-group')].map((group) => group.getAttribute('aria-label'))).toEqual(['Numeric', 'Structured']);
    expect(pills.map((pill) => pill.textContent?.trim())).toEqual(['Float', 'Integer', 'JSON']);
  });

  it('marks the chosen type and tells only another one', async () => {
    const { pill, picked } = await openedOn(['float', 'integer'], 'float');
    expect(pill('Float').getAttribute('aria-pressed')).toBe('true');

    pill('Float').click();
    expect(picked).not.toHaveBeenCalled();

    pill('Integer').click();
    expect(picked).toHaveBeenCalledExactlyOnceWith('integer');
  });

  it('describes a chosen type that it cannot give', async () => {
    const { element, pills } = await openedOn(['float'], 'array', 'Array of float');

    expect(element.querySelector('.chosen')?.textContent).toBe('Array of float');
    expect(pills.some((pill) => pill.getAttribute('aria-pressed') === 'true')).toBe(false);
  });
});
