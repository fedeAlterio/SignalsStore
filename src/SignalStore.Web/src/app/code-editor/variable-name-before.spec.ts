import { asWrittenInAScript, variableNameBefore } from './variable-name-before';

describe('the name of a variable in a script', () => {
  it.each([
    ['kitchen.target - kitchen.te', { length: 10, path: 'kitchen.te' }],
    ['return kitchen.', { length: 8, path: 'kitchen.' }],
    ['Variables.kit', { length: 3, path: 'kit' }],
    ['room.@flo', { length: 9, path: 'room.flo' }],
    ['1 + ', { length: 0, path: '' }],
    ['2.5', { length: 0, path: '' }],
  ])('is the one that ends at the caret: %s', (text, expected) => {
    expect(variableNameBefore(text)).toEqual(expected);
  });

  it('marks the segments that are words of the language', () => {
    expect(asWrittenInAScript('room.float.value')).toBe('room.@float.value');
  });
});
