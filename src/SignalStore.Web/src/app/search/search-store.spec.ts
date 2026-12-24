import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LiveStreams } from '../signal-store/live-streams';
import { SpacesStore } from '../spaces/spaces-store';
import { SearchStore } from './search-store';

describe('the search of the variables', () => {
  it('starts empty in another space, and stays when the same space gets another client', () => {
    const selected = signal({ name: 'home' });
    TestBed.configureTestingModule({ providers: [SearchStore, { provide: SpacesStore, useValue: { selected } }, { provide: LiveStreams, useValue: {} }] });
    const search = TestBed.inject(SearchStore);
    search.text.set('temperature');
    search.kinds.set(['computed']);

    selected.set({ name: 'home' });
    expect([search.text(), search.kinds()]).toEqual(['temperature', ['computed']]);

    selected.set({ name: 'orders' });
    expect([search.text(), search.kinds()]).toEqual(['', []]);
  });
});
