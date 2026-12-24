import { gridTemplateOf, savedWidthsIn, widthsAfterMovingTheEdge } from './column-widths';

describe('the widths of the columns', () => {
  it('moves space between the two columns that share the edge', () => {
    expect(widthsAfterMovingTheEdge([200, 100, 300, 88], 0, 30)).toEqual([230, 70, 300, 88]);
    expect(widthsAfterMovingTheEdge([200, 100, 300, 88], 1, -20)).toEqual([200, 80, 320, 88]);
  });

  it('leaves every column wide enough to grab', () => {
    expect(widthsAfterMovingTheEdge([200, 100, 88], 0, 500)).toEqual([240, 60, 88]);
    expect(widthsAfterMovingTheEdge([200, 100, 88], 0, -500)).toEqual([60, 240, 88]);
    expect(widthsAfterMovingTheEdge([40, 50, 88], 0, 10)).toEqual([40, 50, 88]);
  });

  it('keeps the proportions when the window changes and the width of the buttons', () => {
    expect(gridTemplateOf([200, 100, 88])).toBe('minmax(0, 200fr) minmax(0, 100fr) 88px');
  });

  it('ignores saved widths that do not fit the table', () => {
    expect(savedWidthsIn('[200,100,88]', 3)).toEqual([200, 100, 88]);
    for (const text of [null, '', '{', '[1,2]', '[1,2,"x"]', '[1,2,0]']) expect(savedWidthsIn(text, 3)).toBeUndefined();
  });
});
