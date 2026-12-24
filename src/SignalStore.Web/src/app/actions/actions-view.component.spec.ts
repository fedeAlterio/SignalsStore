import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import type { Action } from '@signalstore/client';
import { Deletions } from '../dialogs/deletions';
import { OpenDialog } from '../dialogs/open-dialog';
import { SignalStoreConnection } from '../signal-store/signal-store-connection';
import { SpacesStore } from '../spaces/spaces-store';
import { ActionsViewComponent } from './actions-view.component';
import { letDialogsOpenInTests } from '../shared/dialogs-that-open-in-tests';

const resetAlarm: Action = { name: 'resetAlarm', definition: { source: 'room1.alarm = false;' }, reads: [], writes: ['room1.alarm'] };

const spaceNamed = (name: string) => ({ name, listActions: vi.fn(async (): Promise<readonly Action[]> => [resetAlarm]), removeAction: vi.fn(async () => undefined) });

describe('the view of the actions', () => {
  beforeEach(letDialogsOpenInTests);

  const openedOn = async (space: ReturnType<typeof spaceNamed>) => {
    const selected = signal(space);
    TestBed.configureTestingModule({
      providers: [Deletions, OpenDialog, { provide: SpacesStore, useValue: { selected } }, { provide: SignalStoreConnection, useValue: { client: () => ({ space: () => selected() }) } }],
    });
    const fixture = TestBed.createComponent(ActionsViewComponent);
    await fixture.whenStable();
    return { fixture, selected, view: fixture.componentInstance, element: fixture.nativeElement as HTMLElement };
  };

  it('keeps the open dialog when another token gives another client of the same space', async () => {
    const { fixture, selected, view } = await openedOn(spaceNamed('villa'));
    view.add();

    selected.set(spaceNamed('villa'));
    await fixture.whenStable();

    expect(view.dialog()).toBeDefined();
  });

  it('closes the open dialog when another space is chosen', async () => {
    const { fixture, selected, view } = await openedOn(spaceNamed('villa'));
    view.add();

    selected.set(spaceNamed('garden'));
    await fixture.whenStable();

    expect(view.dialog()).toBeUndefined();
  });

  it('deletes with the newest token', async () => {
    const { selected, view } = await openedOn(spaceNamed('villa'));
    view.askBeforeDeleting('resetAlarm');
    const withTheNewToken = spaceNamed('villa');
    selected.set(withTheNewToken);

    const dialog = TestBed.inject(OpenDialog).current();
    if (dialog?.kind === 'confirmation') await dialog.confirmation.work();

    expect(withTheNewToken.removeAction).toHaveBeenCalledWith('resetAlarm');
  });

  it('does not open a dialog over the one that asks before deleting', async () => {
    const { fixture, view } = await openedOn(spaceNamed('villa'));

    view.edit('resetAlarm');
    view.askBeforeDeleting('resetAlarm');
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve));

    expect(view.dialog()).toBeUndefined();
  });

  it('tells that the actions could not be read instead of loading forever', async () => {
    const space = spaceNamed('villa');
    space.listActions.mockRejectedValue(new Error('Refused'));

    const { element, fixture } = await openedOn(space);
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Refused');
  });
});
