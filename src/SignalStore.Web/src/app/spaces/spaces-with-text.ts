import type { Space } from '@signalstore/client';

export function spacesWithText(spaces: readonly Space[], text: string): readonly Space[] {
  const wanted = text.trim().toLowerCase();
  return spaces.filter(({ name }) => name.toLowerCase().includes(wanted));
}
