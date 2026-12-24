import type { CodeProblem } from './code-editor-types';

const problemWithItsPosition = /^(?:[\w.]+: )?\((\d+),(\d+)\): (?:\[\w+\] )?(.*)$/;

export function problemsInARejection(rejection: string): readonly CodeProblem[] {
  return rejection.split(/\r?\n/).filter((line) => line.trim() !== '').map(problemIn);
}

function problemIn(line: string): CodeProblem {
  const [, lineNumber, column, message] = problemWithItsPosition.exec(line) ?? [];
  return message === undefined ? { message: line } : { message, position: { line: Number(lineNumber), column: Number(column) } };
}
