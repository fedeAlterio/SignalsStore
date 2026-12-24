import { isVariablePath } from '@signalstore/client';

const maximumPartsOfAPath = 8;

export function problemOfThePath(path: string): string | undefined {
  const written = path.trim();
  if (written === '') return 'Write a path.';
  if (!/^\p{Ll}/u.test(written)) return 'A path starts with a lowercase letter.';
  if (written.split('.').length > maximumPartsOfAPath) return `A path has at most ${maximumPartsOfAPath} parts.`;
  return isVariablePath(written) ? undefined : 'Each part has letters, digits and underscores only, at most 100 of them, and does not start with a digit.';
}

export function startOfAPathIn(namespace: string | undefined): string {
  return namespace === undefined ? '' : `${namespace}.`;
}
