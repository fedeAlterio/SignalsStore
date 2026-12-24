import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import type { Variable } from '@signalstore/client';
import { SpacesStore } from '../spaces/spaces-store';
import { VariableDialogComponent } from './variable-dialog.component';
import { letDialogsOpenInTests } from '../shared/dialogs-that-open-in-tests';

const nightly: Variable = {
  path: 'home.umidità',
  value: null,
  valueChangedAt: '2026-12-22T08:00:00Z',
  definition: { kind: 'cronJob', expression: '0 3 * * *', recovery: 'skipMissed' },
  reads: [],
  writes: [],
  description: 'Every night',
  tags: [],
  createdAt: '2026-12-22T08:00:00Z',
  definitionChangedAt: '2026-12-22T08:00:00Z',
};

describe('the dialog of a variable', () => {
  beforeEach(letDialogsOpenInTests);

  const openedOn = async (opened: Variable, stored: Variable = opened) => {
    const space = { readVariables: vi.fn(async () => [stored]), changeMetadata: vi.fn(async () => undefined), addVariables: vi.fn(async () => undefined) };
    TestBed.configureTestingModule({ providers: [{ provide: SpacesStore, useValue: { selected: signal(space) } }] });
    const fixture = TestBed.createComponent(VariableDialogComponent);
    fixture.componentRef.setInput('edited', { kind: 'existing', variable: opened });
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const write = (label: string, text: string) => {
      const field = element.querySelector<HTMLInputElement>(`input[aria-label="${label}"]`)!;
      field.value = text;
      field.dispatchEvent(new Event('input'));
    };
    const save = async () => {
      element.querySelector('form')!.dispatchEvent(new Event('submit'));
      await fixture.whenStable();
      await new Promise((resolve) => setTimeout(resolve));
      await fixture.whenStable();
    };
    return { space, element, write, save };
  };

  it('does not define again what only got another description', async () => {
    const { space, write, save } = await openedOn(nightly);

    write('Description', 'Every night at three');
    await save();

    expect(space.addVariables).not.toHaveBeenCalled();
    expect(space.changeMetadata).toHaveBeenCalledWith([{ path: nightly.path, description: 'Every night at three', tags: [] }]);
  });

  it('defines again what got another definition, whatever its path', async () => {
    const { space, write, save } = await openedOn(nightly);

    write('Fires at', '0 4 * * *');
    await save();

    expect(space.addVariables).toHaveBeenCalledWith([expect.objectContaining({ path: nightly.path, definition: { kind: 'cronJob', expression: '0 4 * * *', recovery: 'skipMissed' } })], 'overwrite');
  });

  it('does not overwrite what someone else changed in the meantime', async () => {
    const { space, element, write, save } = await openedOn(nightly, { ...nightly, definition: { kind: 'cronJob', expression: '0 5 * * *' }, definitionChangedAt: '2026-12-22T09:00:00Z' });

    write('Fires at', '0 4 * * *');
    await save();

    expect(space.addVariables).not.toHaveBeenCalled();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Someone else changed');
  });
});
