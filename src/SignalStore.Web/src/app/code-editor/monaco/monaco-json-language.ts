import * as monaco from 'monaco-editor/editor/editor.api';

export const jsonLanguageId = 'signalstore-json';

const tokenizer: monaco.languages.IMonarchLanguage = {
  tokenizer: {
    root: [
      [/"(?:[^"\\]|\\.)*"(?=\s*:)/, 'string.key'],
      [/"(?:[^"\\]|\\.)*"/, 'string'],
      [/-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?/, 'number'],
      [/\b(?:true|false|null)\b/, 'keyword'],
      [/[{}[\],:]/, 'delimiter'],
    ],
  },
};

const configuration: monaco.languages.LanguageConfiguration = {
  brackets: [['{', '}'], ['[', ']']],
  autoClosingPairs: [{ open: '{', close: '}' }, { open: '[', close: ']' }, { open: '"', close: '"', notIn: ['string'] }],
  surroundingPairs: [{ open: '{', close: '}' }, { open: '[', close: ']' }, { open: '"', close: '"' }],
};

export function registerJsonLanguage(): void {
  monaco.languages.register({ id: jsonLanguageId, aliases: ['JSON'] });
  monaco.languages.setLanguageConfiguration(jsonLanguageId, configuration);
  monaco.languages.setMonarchTokensProvider(jsonLanguageId, tokenizer);
}
