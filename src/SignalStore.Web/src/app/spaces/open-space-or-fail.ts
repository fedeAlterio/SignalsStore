import type { SpaceClient } from '@signalstore/client';

export function openSpaceOrFail(space: SpaceClient | undefined): SpaceClient {
  if (space === undefined) throw new Error('No space is open.');
  return space;
}
