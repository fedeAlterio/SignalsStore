import { TestBed } from '@angular/core/testing';
import { KindAndTypeFilterComponent } from './kind-and-type-filter.component';

describe('the filter by kind and type', () => {
  const opened = async () => {
    const fixture = TestBed.createComponent(KindAndTypeFilterComponent);
    fixture.componentRef.setInput('kinds', []);
    fixture.componentRef.setInput('types', []);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const press = async (label: string, within = '') => {
      [...element.querySelectorAll<HTMLButtonElement>(`${within} button`)].find((button) => button.textContent?.trim() === label)!.click();
      await fixture.whenStable();
    };
    return { filter: fixture.componentInstance, element, press, label: () => element.querySelector('.label')?.textContent };
  };

  it('chooses several kinds, and all of them again', async () => {
    const { filter, press, label } = await opened();

    await press('Computed');
    await press('Effect');
    expect(filter.kinds()).toEqual(['computed', 'effect']);
    expect(label()).toBe('Computed, Effect');

    await press('All');
    expect(filter.kinds()).toEqual([]);
    expect(label()).toBe('All types');
  });

  it('chooses one type or a whole family', async () => {
    const { filter, press, label } = await opened();

    await press('JSON');
    await press('Numeric');
    expect(filter.types()).toEqual(['json', 'integer', 'float', 'rangedFloat']);
    expect(label()).toBe('Numeric, JSON');

    await press('Float');
    expect(filter.types()).toEqual(['json', 'integer', 'rangedFloat']);
  });

  it('clears kinds and types together', async () => {
    const { filter, element, press } = await opened();
    await press('Plain');
    await press('Color', '[aria-label="Color"]');
    expect([filter.kinds(), filter.types()]).toEqual([['plain'], ['color']]);

    element.querySelector<HTMLButtonElement>('[aria-label="Clear the kinds and types"]')!.click();

    expect([filter.kinds(), filter.types()]).toEqual([[], []]);
  });
});
