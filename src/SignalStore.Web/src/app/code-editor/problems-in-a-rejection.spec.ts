import { problemsInARejection } from './problems-in-a-rejection';

describe('the problems in a rejection', () => {
  it('have the position that the compiler gives', () => {
    expect(problemsInARejection("(1,8): The name 'x' does not exist.\r\n(2,1): ; expected")).toEqual([
      { message: "The name 'x' does not exist.", position: { line: 1, column: 8 } },
      { message: '; expected', position: { line: 2, column: 1 } },
    ]);
  });

  it('leave out the path and the inner name of the script', () => {
    expect(problemsInARejection("room1.oven.deviation: (1,33): [computed0] The name 'x' does not exist.")).toEqual([{ message: "The name 'x' does not exist.", position: { line: 1, column: 33 } }]);
  });

  it('can have no position', () => {
    expect(problemsInARejection('The variable reads itself.')).toEqual([{ message: 'The variable reads itself.' }]);
  });
});
