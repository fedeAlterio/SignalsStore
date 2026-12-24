import { signal, type Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import type { Action, ActionOutcome } from '@signalstore/client';
import { SpacesStore } from '../spaces/spaces-store';
import { ActionDialogComponent } from './action-dialog.component';
import { ActionsStore } from './actions-store';
import { RunActionDialogComponent } from './run-action-dialog.component';
import { letDialogsOpenInTests } from '../shared/dialogs-that-open-in-tests';

const raise: Action = {
  name: 'raise',
  reads: [],
  writes: ['room1.count'],
  definition: { source: 'room1.count = room1.count + amount;', parameters: [{ name: 'amount', type: 'integer' }], coalescing: 'everyInvocationRuns' },
};

const opened = async <TComponent>(component: Type<TComponent>, inputs: Readonly<Record<string, unknown>>, stored: readonly Action[], outcome: ActionOutcome = { kind: 'applied', changed: [] }) => {
  const space = { listActions: vi.fn(async () => stored), setAction: vi.fn(async () => undefined), invokeActions: vi.fn(async () => [outcome]) };
  TestBed.configureTestingModule({ providers: [ActionsStore, { provide: SpacesStore, useValue: { selected: signal(space) } }] });
  const fixture = TestBed.createComponent(component);
  Object.entries(inputs).forEach(([name, value]) => fixture.componentRef.setInput(name, value));
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;
  const write = (label: string, text: string) => {
    const field = element.querySelector<HTMLInputElement>(`input[aria-label="${label}"]`)!;
    field.value = text;
    field.dispatchEvent(new Event('input'));
  };
  const confirm = async () => {
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  };
  return { space, element, component: fixture.componentInstance, write, confirm };
};

beforeEach(letDialogsOpenInTests);

describe('the dialog of an action', () => {
  it('does not overwrite what someone else changed in the meantime', async () => {
    const { space, element, write, confirm } = await opened(ActionDialogComponent, { edited: { kind: 'existing', action: raise } }, [{ ...raise, definition: { ...raise.definition, source: 'room1.count = 0;' } }]);

    write('Parameter 1', 'quantity');
    await confirm();

    expect(space.setAction).not.toHaveBeenCalled();
    expect(element.textContent).toContain('Someone else changed');
  });

  it('does not replace an action when a new one gets its name', async () => {
    const { space, element, component, confirm } = await opened(ActionDialogComponent, { edited: { kind: 'new' } }, [raise]);

    component.change({ name: 'raise', source: 'room1.count = 0;' });
    await confirm();

    expect(space.setAction).not.toHaveBeenCalled();
    expect(element.textContent).toContain('already exists');
  });
});

describe('the dialog that runs an action', () => {
  it('sends each argument with its type and tells what changed', async () => {
    const { space, element, write, confirm } = await opened(RunActionDialogComponent, { action: raise }, [raise], { kind: 'applied', changed: ['room1.count'] });

    write('amount', '3');
    await confirm();

    expect(space.invokeActions).toHaveBeenCalledWith([{ action: 'raise', arguments: { amount: 3 } }]);
    expect(element.querySelector('[role="status"]')?.textContent).toContain('room1.count');
  });

  it('does not run with an argument that is not valid', async () => {
    const { space, element, write, confirm } = await opened(RunActionDialogComponent, { action: raise }, [raise]);

    write('amount', 'many');
    await confirm();

    expect(space.invokeActions).not.toHaveBeenCalled();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('whole number');
  });

  it('shows why the action was rejected', async () => {
    const { element, confirm } = await opened(RunActionDialogComponent, { action: raise }, [raise], { kind: 'rejected', message: 'Close the door.' });

    await confirm();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Close the door.');
  });
});
