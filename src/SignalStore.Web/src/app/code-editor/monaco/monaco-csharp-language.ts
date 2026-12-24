import * as monaco from 'monaco-editor/editor/editor.api';
import { conf as csharpConfiguration, language as csharpLanguage } from 'monaco-editor/languages/definitions/csharp/csharp';

export const csharpLanguageId = 'signalstore-csharp';
export const darkThemeId = 'signalstore-dark';

const scriptApi = /(?:Functions|Json|Variables|Platform|ComputedBody|EffectBody|Math|Calc|Color|Convert|Orientation|Time|TimeSpan|DateTimeOffset|Vector3D|Quaternion|CultureInfo)\b/;
const methodName = /[a-zA-Z_]\w*(?=\s*\()/;

export function registerCsharpLanguage(): void {
  monaco.languages.register({ id: csharpLanguageId, aliases: ['C#'] });
  monaco.languages.setLanguageConfiguration(csharpLanguageId, csharpConfiguration);
  monaco.languages.setMonarchTokensProvider(csharpLanguageId, withTheScriptApi(csharpLanguage));
  monaco.editor.defineTheme(darkThemeId, themeOfThePage());
}

function withTheScriptApi(language: monaco.languages.IMonarchLanguage): monaco.languages.IMonarchLanguage {
  const tokenizer = language.tokenizer;
  return {
    ...language,
    tokenizer: {
      ...tokenizer,
      root: [
        [scriptApi, { token: 'type.script', next: '@qualified' }],
        [methodName, { cases: { '@keywords': { token: 'keyword.$0', next: '@qualified' }, '@default': { token: 'function', next: '@qualified' } } }],
        ...(tokenizer['root'] ?? []),
      ],
      qualified: [[methodName, { cases: { '@keywords': 'keyword.$0', '@default': 'function' } }], ...(tokenizer['qualified'] ?? [])],
    },
  };
}

function themeOfThePage(): monaco.editor.IStandaloneThemeData {
  const styles = getComputedStyle(document.documentElement);
  const color = (name: string): string => styles.getPropertyValue(name).trim();
  const tokenColor = (name: string): string => color(name).replace('#', '');
  return {
    base: 'vs-dark',
    inherit: true,
    rules: [
      { token: '', foreground: tokenColor('--text') },
      { token: 'keyword', foreground: tokenColor('--syntax-keyword') },
      { token: 'type.script', foreground: tokenColor('--syntax-builtin') },
      { token: 'function', foreground: tokenColor('--syntax-function') },
      { token: 'number', foreground: tokenColor('--syntax-number') },
      { token: 'string.key', foreground: tokenColor('--syntax-builtin') },
      { token: 'string', foreground: tokenColor('--syntax-string') },
      { token: 'comment', foreground: tokenColor('--text-faint'), fontStyle: 'italic' },
      { token: 'delimiter', foreground: tokenColor('--text-secondary') },
    ],
    colors: {
      'editor.background': color('--bg-elevated'),
      'editor.foreground': color('--text'),
      'editorGutter.background': color('--bg'),
      'editorLineNumber.foreground': color('--text-faint'),
      'editorLineNumber.activeForeground': color('--text'),
      'editorCursor.foreground': color('--text'),
      'editor.lineHighlightBorder': color('--bg-hover'),
      'editorWidget.background': color('--bg'),
      'editorWidget.border': color('--border'),
      'editorSuggestWidget.background': color('--bg'),
      'editorSuggestWidget.border': color('--border'),
      'editorSuggestWidget.selectedBackground': color('--bg-active'),
      'editorHoverWidget.background': color('--bg'),
      'editorHoverWidget.border': color('--border'),
      focusBorder: color('--focus'),
    },
  };
}
