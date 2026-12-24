import type { SpaceClient } from '@signalstore/client';

const pathsSuggestedInAnInput = 8;
export const pathsSuggestedInAScript = 50;

export async function pathsThatMatch(space: SpaceClient | undefined, text: string, take = pathsSuggestedInAnInput): Promise<readonly string[]> {
  const page = await space?.searchVariables({ text, order: 'path', take });
  return page?.variables.map(({ path }) => path) ?? [];
}
