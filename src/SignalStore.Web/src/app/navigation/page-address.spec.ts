import { TestBed } from '@angular/core/testing';
import { OpenDialog } from '../dialogs/open-dialog';
import { PageAddress } from './page-address';
import { allSpaces, placeInTheSpace } from './place';

const theBrowserGoesTo = (address: string) => {
  history.replaceState(null, '', address);
  window.dispatchEvent(new PopStateEvent('popstate'));
};

describe('the address of the page', () => {
  beforeEach(() => history.replaceState(null, '', '/'));

  it('opens the place written in it', () => {
    history.replaceState(null, '', '/?space=home&view=functions');

    expect(TestBed.inject(PageAddress).place()).toEqual(placeInTheSpace('home', 'functions'));
  });

  it('is written when another place is shown', () => {
    TestBed.inject(PageAddress).goTo(placeInTheSpace('home', 'actions'));

    expect(location.search).toBe('?space=home&view=actions');
  });

  it('follows the back button', () => {
    const address = TestBed.inject(PageAddress);
    address.goTo(placeInTheSpace('home'));

    theBrowserGoesTo('/');

    expect(address.place()).toEqual(allSpaces);
  });

  it('closes the open dialog when the place changes', () => {
    TestBed.configureTestingModule({ providers: [OpenDialog] });
    const dialog = TestBed.inject(OpenDialog);
    TestBed.inject(PageAddress).goTo(placeInTheSpace('home'));
    dialog.show({ kind: 'valuesPersistence', namespacePath: undefined });

    theBrowserGoesTo('/');

    expect(dialog.current()).toBeUndefined();
  });
});
