import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import type { Action } from '@signalstore/client';
import { SpacesStore } from '../spaces/spaces-store';
import { ActionsStore } from './actions-store';

const lightsOff: Action = { name: 'lightsOff', definition: { source: 'livingRoom.isLightOn = false;' }, reads: [], writes: ['livingRoom.isLightOn'] };

const spaceNamed = (name: string, stored: readonly Action[]) => ({ name, listActions: vi.fn(async () => stored), setAction: vi.fn(async () => undefined) });

describe('the store of the actions', () => {
  const openedOn = (space: ReturnType<typeof spaceNamed>) => {
    const selected = signal(space);
    TestBed.configureTestingModule({ providers: [ActionsStore, { provide: SpacesStore, useValue: { selected } }] });
    return { selected, actions: TestBed.inject(ActionsStore) };
  };

  it('adds the action to the space where the save started', async () => {
    const [home, orders] = [spaceNamed('home', []), spaceNamed('orders', [])];
    const { selected, actions } = openedOn(home);

    const save = actions.add(lightsOff);
    selected.set(orders);
    await save;

    expect(home.setAction).toHaveBeenCalledWith('lightsOff', lightsOff.definition);
    expect(orders.setAction).not.toHaveBeenCalled();
  });

  it('changes the action in the space where the save started', async () => {
    const [home, orders] = [spaceNamed('home', [lightsOff]), spaceNamed('orders', [lightsOff])];
    const { selected, actions } = openedOn(home);

    const save = actions.change(lightsOff, lightsOff);
    selected.set(orders);
    await save;

    expect(home.setAction).toHaveBeenCalledOnce();
    expect(orders.setAction).not.toHaveBeenCalled();
  });
});
