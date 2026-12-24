const nameAtTheEnd = /[\p{L}_@][\p{L}\p{Nd}_@.]*$/u;
const rootOfEveryVariable = 'Variables.';
const wordsOfTheLanguage: ReadonlySet<string> = new Set(
  ('abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach ' +
    'goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short ' +
    'sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while').split(' ')
);

export interface VariableNameBefore {
  readonly length: number;
  readonly path: string;
}

export function variableNameBefore(text: string): VariableNameBefore {
  const written = nameAtTheEnd.exec(text)?.[0] ?? '';
  const name = written.startsWith(rootOfEveryVariable) ? written.slice(rootOfEveryVariable.length) : written;
  return { length: name.length, path: name.replaceAll('@', '') };
}

export function asWrittenInAScript(path: string): string {
  return path.split('.').map((segment) => (wordsOfTheLanguage.has(segment) ? `@${segment}` : segment)).join('.');
}
