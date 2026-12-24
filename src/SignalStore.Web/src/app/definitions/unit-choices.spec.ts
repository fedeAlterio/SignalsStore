import { unitChoicesOf, withTheChosen } from './unit-choices';

const choices = unitChoicesOf([{ code: 'kWh', dimension: 'energy', semantics: ['gauge', 'counter'] }]);

describe('the units to choose from', () => {
  it('are one for each meaning of the number, after no unit', () => {
    expect(choices.map(({ label, hint }) => [label, hint])).toEqual([['No unit', undefined], ['kWh', 'gauge, energy'], ['kWh', 'counter, energy']]);
  });

  it('include the unit in use, also when the list does not know it', () => {
    expect(withTheChosen(choices, { kind: 'counter', unit: 'kWh' }).chosen).toBe(choices[2]?.value);
    expect(withTheChosen(choices, { kind: 'rate', unit: 'mol/s' }).choices.at(-1)).toMatchObject({ label: 'mol/s', hint: 'rate' });
  });

  it('show a number without a declared meaning as one without a unit', () => {
    expect(withTheChosen(choices, { kind: 'unspecified' })).toEqual({ choices, chosen: undefined });
  });
});
