import { SignalStoreClient } from '@signalstore/client';
import { pathsToFollow } from './paths-of-a-space';

const client = new SignalStoreClient({ address: 'http://localhost' });
const [villa, garden] = [client.space('villa'), client.space('garden')];

describe('the values that are followed', () => {
  const followed = { space: villa, paths: ['a', 'b', 'c'] };

  it('stay the same while they include the rows on screen', () => {
    expect(pathsToFollow(followed, { space: villa, paths: ['b'] }, 500)).toBe(followed);
  });

  it('are those on screen when one is not followed yet', () => {
    expect(pathsToFollow(followed, { space: villa, paths: ['c', 'd'] }, 500)).toEqual({ space: villa, paths: ['c', 'd'] });
  });

  it('change with the space, and stop when nothing is on screen', () => {
    expect(pathsToFollow(followed, { space: garden, paths: ['a'] }, 500)).toEqual({ space: garden, paths: ['a'] });
    expect(pathsToFollow(followed, { space: villa, paths: [] }, 500).paths).toEqual([]);
  });

  it('are never more than one stream can carry', () => {
    expect(pathsToFollow({ space: undefined, paths: [] }, followed, 2).paths).toEqual(['a', 'b']);
  });
});
