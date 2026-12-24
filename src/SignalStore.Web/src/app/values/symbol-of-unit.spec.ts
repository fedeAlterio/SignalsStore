import { symbolOfUnit } from './symbol-of-unit';

describe('the symbol of a unit', () => {
  it('is the one people read when the code is another', () => {
    expect(['Cel', 'm3/h', 'kWh'].map(symbolOfUnit)).toEqual(['°C', 'm³/h', 'kWh']);
  });

  it('is empty for a pure number', () => {
    expect(symbolOfUnit('1')).toBe('');
  });
});
