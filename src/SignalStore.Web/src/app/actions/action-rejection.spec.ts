import { problemsOfTheCondition, problemsOfTheSource } from './action-rejection';

const rejection = "The action 'raise' does not compile: (1,23): [action] The name 'nope' does not exist\r\n(1,12): [condition] The name 'missing' does not exist";

describe('the rejection of an action', () => {
  it('shows each problem beside the script that has it', () => {
    expect(problemsOfTheSource(rejection)).toEqual([{ message: "The name 'nope' does not exist", position: { line: 1, column: 23 } }]);
    expect(problemsOfTheCondition(rejection)).toBe("The name 'missing' does not exist");
  });

  it('keeps what is not about a script', () => {
    expect(problemsOfTheSource("The variable 'room1.x' does not exist.")).toEqual([{ message: "The variable 'room1.x' does not exist." }]);
    expect(problemsOfTheCondition("The variable 'room1.x' does not exist.")).toBeUndefined();
  });
});
