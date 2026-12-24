import type { SpaceClient } from '@signalstore/client';

export interface PathsOfASpace {
  readonly space: SpaceClient | undefined;
  readonly paths: readonly string[];
}

export function areTheSamePaths(one: PathsOfASpace, other: PathsOfASpace): boolean {
  return one.space === other.space && one.paths.length === other.paths.length && one.paths.every((path, index) => path === other.paths[index]);
}

export function pathsToFollow(followed: PathsOfASpace, shown: PathsOfASpace, maximum: number): PathsOfASpace {
  const isEnough = followed.space === shown.space && shown.paths.length > 0 && shown.paths.every((path) => followed.paths.includes(path));
  return isEnough ? followed : { space: shown.space, paths: shown.paths.slice(0, maximum) };
}
