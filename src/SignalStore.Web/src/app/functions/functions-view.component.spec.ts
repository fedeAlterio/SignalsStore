import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import type { FunctionChange, SpaceFunction } from '@signalstore/client';
import { FunctionsStore } from './functions-store';
import { Deletions } from '../dialogs/deletions';
import { OpenDialog } from '../dialogs/open-dialog';
import { PageAddress } from '../navigation/page-address';
import { placeInTheSpace } from '../navigation/place';
import { Notifications } from '../notifications/notifications';
import { SignalStoreConnection } from '../signal-store/signal-store-connection';
import { SpacesStore } from '../spaces/spaces-store';
import { FunctionsViewComponent } from './functions-view.component';

const parameters = [{ name: 'limit', type: { kind: 'float' } }] as const;
const twice: SpaceFunction = { name: 'twice', definition: { kind: 'scalar', parameters, returnType: { kind: 'float' }, body: 'limit * 2' } };
const isAbove: SpaceFunction = { name: 'isAbove', definition: { kind: 'computedBody', parameters, resultType: { kind: 'boolean' }, namespaceVariables: [], body: 'ComputedBody.Create(() => true)' } };

describe('the view of the functions', () => {
  beforeEach(() => history.replaceState(null, '', '/'));

  const opened = async (stored: readonly SpaceFunction[], change: FunctionChange = {}) => {
    const space = { name: 'villa', listFunctions: vi.fn(async () => stored), setFunction: vi.fn(async () => change), removeFunction: vi.fn(async () => change) };
    const selected = signal<typeof space | undefined>(space);
    TestBed.configureTestingModule({
      providers: [Deletions, FunctionsStore, OpenDialog, { provide: SpacesStore, useValue: { selected } }, { provide: SignalStoreConnection, useValue: { client: () => ({ space: () => space }) } }],
    });
    const fixture = TestBed.createComponent(FunctionsViewComponent);
    const settle = async () => {
      await fixture.whenStable();
      await new Promise((resolve) => setTimeout(resolve));
      await fixture.whenStable();
    };
    await settle();
    const element = fixture.nativeElement as HTMLElement;
    const press = async (label: string) => {
      element.querySelector<HTMLButtonElement>(`button[aria-label="${label}"]`)!.click();
      await settle();
    };
    return { space, selected, element, press, functions: TestBed.inject(FunctionsStore), dialog: TestBed.inject(OpenDialog), notifications: TestBed.inject(Notifications) };
  };

  it('shows every kind of function with its signature', async () => {
    const { element } = await opened([twice, isAbove]);

    expect([...element.querySelectorAll('ss-function-row .name')].map((name) => name.textContent)).toEqual(['twice(limit: Float)', 'isAbove(limit: Float)']);
  });

  it('changes the body of a scalar function and nothing else of it', async () => {
    const { space, press, functions } = await opened([twice]);

    await press('Edit twice');
    await functions.saveTheBody(functions.edited()!, 'limit * 3');

    expect(space.setFunction).toHaveBeenCalledWith('twice', { ...twice.definition, body: 'limit * 3' });
  });

  it('saves in the space where the save started, even after leaving it', async () => {
    const { space, selected, press, functions } = await opened([twice]);
    await press('Edit twice');

    const save = functions.saveTheBody(functions.edited()!, 'limit * 3');
    selected.set(undefined);
    await save;

    expect(space.setFunction).toHaveBeenCalledWith('twice', { ...twice.definition, body: 'limit * 3' });
  });

  it('does not open the body after another view is shown', async () => {
    const { functions } = await opened([twice]);
    const address = TestBed.inject(PageAddress);
    address.goTo(placeInTheSpace('home', 'functions'));

    const opening = functions.openTheBodyOf('twice');
    address.goTo(placeInTheSpace('home', 'actions'));
    await opening;

    expect(functions.edited()).toBeUndefined();
  });

  it('asks before deleting, then tells what stopped', async () => {
    const { space, press, dialog, notifications } = await opened([isAbove], { warning: 'These stopped: room1.isHot.' });

    await press('Delete isAbove');
    expect(space.removeFunction).not.toHaveBeenCalled();
    const current = dialog.current();
    if (current?.kind === 'confirmation') await current.confirmation.work();

    expect(space.removeFunction).toHaveBeenCalledWith('isAbove');
    expect(notifications.shown().map(({ text }) => text)).toContain('These stopped: room1.isHot.');
  });

  it('does not open a body over a dialog opened in the meantime', async () => {
    const { functions, dialog } = await opened([isAbove]);

    const opening = functions.openTheBodyOf('isAbove');
    dialog.show({ kind: 'newSpace' });
    await opening;

    expect(functions.edited()).toBeUndefined();
  });

  it('keeps the body being written when a second answer arrives late', async () => {
    const { functions } = await opened([twice, isAbove]);

    const second = functions.openTheBodyOf('isAbove');
    await functions.openTheBodyOf('twice');
    const written = functions.edited();
    await second;
    await functions.openTheBodyOf('isAbove');

    expect(functions.edited()).toBe(written);
  });

  it('says that a function called by scripts cannot be deleted while they call it', async () => {
    const { press, dialog } = await opened([twice]);

    await press('Delete twice');
    const current = dialog.current();

    expect(current?.kind === 'confirmation' && current.confirmation.question).toContain('only if no script calls it');
  });

  it('takes away the row of a function that no longer exists', async () => {
    const { space, element, press, notifications } = await opened([twice]);
    space.listFunctions.mockResolvedValue([]);

    await press('Edit twice');

    expect(notifications.shown().map(({ text }) => text)).toEqual(['The function twice no longer exists.']);
    expect(element.querySelector('ss-function-row')).toBeNull();
  });

  it('keeps what stopped on screen until it is dismissed', async () => {
    vi.useFakeTimers({ toFake: ['setTimeout'] });
    try {
      const notifications = TestBed.inject(Notifications);
      notifications.tellAProblemUntilDismissed('These stopped: room1.isHot.');
      vi.runAllTimers();
      expect(notifications.shown()).toHaveLength(1);
    } finally {
      vi.useRealTimers();
    }
  });
});
