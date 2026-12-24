import { colorOfType } from './color-of-type';
import { describeChosenTypes, familiesOfPlainTypes, withTheFamilyToggled } from './type-families';
import { namesOfPlainTypes } from './variable-types';

describe('the families of the types', () => {
  const numeric = familiesOfPlainTypes[0]!;

  it('hold every type of a plain variable once', () => {
    expect(familiesOfPlainTypes.flatMap(({ types }) => types).sort()).toEqual([...namesOfPlainTypes].sort());
  });

  it('hold types of the same color', () => {
    familiesOfPlainTypes.forEach(({ types }) => expect(new Set(types.map((type) => colorOfType[type])).size).toBe(1));
  });

  it('are chosen whole, then left whole', () => {
    const chosen = withTheFamilyToggled(numeric, ['float', 'json']);

    expect(chosen).toEqual(['json', 'integer', 'float', 'rangedFloat']);
    expect(withTheFamilyToggled(numeric, chosen)).toEqual(['json']);
  });

  it('shorten the description of the chosen types', () => {
    expect(describeChosenTypes([])).toBe('All types');
    expect(describeChosenTypes(['json', 'integer', 'float', 'rangedFloat'])).toBe('Numeric, JSON');
    expect(describeChosenTypes(['integer', 'string', 'json'])).toBe('3 types');
  });
});
