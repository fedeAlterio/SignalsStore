import { problemOfThePath } from './path-problem';

describe('a path', () => {
  it.each(['temperature', 'room1.oven_2.Temperature', 'a.b.c.d.e.f.g.h', 'home.umidità'])('%s is good', (path) => expect(problemOfThePath(path)).toBeUndefined());
  it.each(['', 'Room1', '1line', 'a.1b', 'room1.', 'room1..a', 'a-b', 'a.b.c.d.e.f.g.h.i', `a.${'b'.repeat(101)}`])('%s is a problem', (path) => expect(problemOfThePath(path)).toBeTypeOf('string'));
});
