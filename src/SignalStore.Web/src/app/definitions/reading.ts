export type Problems<TField extends string> = Partial<Readonly<Record<TField, string>>>;

export type Reading<TResult, TField extends string> = { readonly kind: 'read'; readonly result: TResult } | { readonly kind: 'problems'; readonly problems: Problems<TField> };

export function read<TResult>(result: TResult): { readonly kind: 'read'; readonly result: TResult } {
  return { kind: 'read', result };
}

export function problems<TField extends string>(problems: Problems<TField>): { readonly kind: 'problems'; readonly problems: Problems<TField> } {
  return { kind: 'problems', problems };
}

export function problemsOf<TField extends string>(reading: Reading<unknown, TField>): Problems<TField> {
  return reading.kind === 'problems' ? reading.problems : {};
}
