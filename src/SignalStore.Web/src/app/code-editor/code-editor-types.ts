export type CodeLanguage = 'csharp' | 'json';

export interface CodePosition {
  readonly line: number;
  readonly column: number;
}

export type SuggestVariables = (text: string) => Promise<readonly string[]>;

export type CodeProblem = { readonly message: string; readonly position?: CodePosition };
