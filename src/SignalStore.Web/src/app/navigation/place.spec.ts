import { allSpaces, placeInTheQuery, placeInTheSpace, queryOf } from './place';

describe('the place shown by the page', () => {
  it.each([allSpaces, placeInTheSpace('home'), placeInTheSpace('home', 'actions'), placeInTheSpace('orders & tasks', 'functions')])('is the same after a trip through the address: %o', (place) => {
    expect(placeInTheQuery(queryOf(place))).toEqual(place);
  });

  it('is the list of the spaces when the address names none', () => {
    expect(placeInTheQuery('')).toEqual(allSpaces);
    expect(placeInTheQuery('?space=&view=actions')).toEqual(allSpaces);
  });

  it('is the variables of the space when the address has an unknown view', () => {
    expect(placeInTheQuery('?space=home&view=other')).toEqual(placeInTheSpace('home', 'variables'));
  });
});
