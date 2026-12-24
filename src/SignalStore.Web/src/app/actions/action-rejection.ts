import type { CodeProblem } from '../code-editor/code-editor-types';
import { problemsInARejection } from '../code-editor/problems-in-a-rejection';

const introduction = /^The action '[^']*' does not compile: /;
const markOfTheCondition = '[condition]';

export function problemsOfTheSource(rejection: string): readonly CodeProblem[] {
  return problemsInARejection(linesOf(rejection).filter((line) => !line.includes(markOfTheCondition)).join('\n'));
}

export function problemsOfTheCondition(rejection: string): string | undefined {
  const messages = problemsInARejection(linesOf(rejection).filter((line) => line.includes(markOfTheCondition)).join('\n')).map(({ message }) => message);
  return messages.length === 0 ? undefined : messages.join('\n');
}

function linesOf(rejection: string): readonly string[] {
  return rejection.replace(introduction, '').split(/\r?\n/);
}
