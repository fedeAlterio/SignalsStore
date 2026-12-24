import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import type { Space } from '@signalstore/client';
import { OpenDialog } from '../dialogs/open-dialog';
import { PageAddress } from '../navigation/page-address';
import { placeInTheSpace } from '../navigation/place';
import { SignalStoreConnection } from '../signal-store/signal-store-connection';
import { SpacesStore } from './spaces-store';
import { SpacesViewComponent } from './spaces-view.component';

const spaceNamed = (name: string): Space => ({ name, createdAt: '2026-01-02T03:04:05Z' });

describe('the view of the spaces', () => {
  beforeEach(() => history.replaceState(null, '', '/'));

  const openedWith = async (listSpaces: () => Promise<readonly Space[]>) => {
    TestBed.configureTestingModule({
      providers: [OpenDialog, SpacesStore, { provide: SignalStoreConnection, useValue: { client: signal({ listSpaces, space: (name: string) => ({ name }) }) } }],
    });
    const fixture = TestBed.createComponent(SpacesViewComponent);
    await vi.waitUntil(() => TestBed.inject(SpacesStore).load().kind !== 'loading');
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const names = () => [...element.querySelectorAll('ss-space-card .name')].map((name) => name.textContent);
    return { fixture, element, names, view: fixture.componentInstance };
  };

  it('shows a card for each space', async () => {
    const { names } = await openedWith(async () => [spaceNamed('home'), spaceNamed('orders')]);

    expect(names()).toEqual(['home', 'orders']);
  });

  it('keeps the cards whose name has the searched text', async () => {
    const { fixture, names, view } = await openedWith(async () => [spaceNamed('home'), spaceNamed('orders')]);

    view.text.set(' ORD ');
    await fixture.whenStable();

    expect(names()).toEqual(['orders']);
  });

  it('enters the space of the pressed card', async () => {
    const { element } = await openedWith(async () => [spaceNamed('home')]);

    element.querySelector<HTMLElement>('ss-space-card a')?.click();

    expect(TestBed.inject(PageAddress).place()).toEqual(placeInTheSpace('home'));
    expect(TestBed.inject(SpacesStore).selected()?.name).toBe('home');
  });

  it('goes back to the cards without the deleted space', async () => {
    const { names, fixture } = await openedWith(vi.fn(async () => [spaceNamed('orders')]).mockResolvedValueOnce([spaceNamed('home'), spaceNamed('orders')]));
    TestBed.inject(PageAddress).goTo(placeInTheSpace('home'));

    TestBed.inject(SpacesStore).leaveTheDeletedSpace('home');
    await fixture.whenStable();

    expect(names()).toEqual(['orders']);
    expect(location.search).toBe('');
  });

  it('stays in the space entered while another one was being deleted', async () => {
    await openedWith(async () => [spaceNamed('home'), spaceNamed('orders')]);
    TestBed.inject(PageAddress).goTo(placeInTheSpace('orders'));

    TestBed.inject(SpacesStore).leaveTheDeletedSpace('home');

    expect(TestBed.inject(PageAddress).place()).toEqual(placeInTheSpace('orders'));
  });

  it('tells why the spaces could not be read', async () => {
    const { element } = await openedWith(async () => Promise.reject(new Error('The server is away.')));

    expect(element.querySelector('[role=alert]')?.textContent).toContain('The server is away.');
  });
});
