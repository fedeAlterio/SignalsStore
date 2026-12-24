import type { NewVariable, SpaceClient, Variable, VariableMetadata } from '@signalstore/client';
import { changedBySomeoneElse } from './changed-by-someone-else';

export async function changeOnlyTheMetadata(space: SpaceClient, opened: Variable, metadata: VariableMetadata): Promise<void> {
  await refuseIfSomeoneElseChanged(space, opened);
  await space.changeMetadata([metadata]);
}

export async function defineAgain(space: SpaceClient, opened: Variable, changed: NewVariable): Promise<void> {
  await refuseIfSomeoneElseChanged(space, opened);
  await space.addVariables([changed], 'overwrite');
}

async function refuseIfSomeoneElseChanged(space: SpaceClient, opened: Variable): Promise<void> {
  const [stored] = await space.readVariables([opened.path]);
  if (stored === undefined) throw new Error('This variable no longer exists.');
  if (whatCanBeEditedOf(stored) !== whatCanBeEditedOf(opened)) throw changedBySomeoneElse('variable');
}

function whatCanBeEditedOf({ definition, description, tags, definitionChangedAt }: Variable): string {
  return JSON.stringify([definition, description, tags, definitionChangedAt]);
}
