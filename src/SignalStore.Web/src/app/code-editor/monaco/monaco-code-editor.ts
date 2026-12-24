import * as monaco from 'monaco-editor/editor/editor.api';
import type { CodeLanguage, CodePosition, CodeProblem, SuggestVariables } from '../code-editor-types';
import './monaco-editor-features';
import { jsonLanguageId, registerJsonLanguage } from './monaco-json-language';
import { csharpLanguageId, darkThemeId, registerCsharpLanguage } from './monaco-csharp-language';
import { registerVariableCompletion, suggestVariablesIn } from './monaco-variable-completion';

export interface MonacoCodeEditorSettings {
  readonly value: string;
  readonly ariaLabel: string;
  readonly readOnly: boolean;
  readonly language: CodeLanguage;
  readonly suggestVariables: SuggestVariables | undefined;
}

const fontSize = 13;
const lineHeight = 20;
const languageIds: Record<CodeLanguage, string> = { csharp: csharpLanguageId, json: jsonLanguageId };
const tabSizes: Record<CodeLanguage, number> = { csharp: 4, json: 2 };
const quickSuggestionsDelay = 100;
const ownerOfTheProblems = 'script';

self.MonacoEnvironment = {
  getWorker: () => new Worker(new URL('./monaco-editor.worker', import.meta.url), { type: 'module' }),
};
registerCsharpLanguage();
registerJsonLanguage();
registerVariableCompletion();
document.fonts.ready.then(() => monaco.editor.remeasureFonts()).catch((error) => console.warn('Editor fonts failed to load', error));

export class MonacoCodeEditor {
  private readonly editor: monaco.editor.IStandaloneCodeEditor;
  private readonly contentChangeSubscription: monaco.IDisposable;
  private readonly variableSuggestions: monaco.IDisposable | undefined;

  constructor(host: HTMLElement, settings: MonacoCodeEditorSettings, onValueChanged: (value: string) => void) {
    this.editor = monaco.editor.create(host, {
      value: settings.value,
      language: languageIds[settings.language],
      theme: darkThemeId,
      ariaLabel: settings.ariaLabel,
      readOnly: settings.readOnly,
      automaticLayout: true,
      fixedOverflowWidgets: true,
      minimap: { enabled: false },
      scrollBeyondLastLine: false,
      fontFamily: getComputedStyle(document.documentElement).getPropertyValue('--font-mono').trim(),
      fontSize,
      lineHeight,
      lineNumbersMinChars: 3,
      tabSize: tabSizes[settings.language],
      renderLineHighlight: 'line',
      wordBasedSuggestions: 'off',
      quickSuggestionsDelay,
      acceptSuggestionOnEnter: 'smart',
      suggest: { showIcons: false },
      padding: { top: 8, bottom: 8 },
      overviewRulerLanes: 0,
      contextmenu: false,
    });
    this.contentChangeSubscription = this.editor.onDidChangeModelContent(() => onValueChanged(this.editor.getValue()));
    const model = this.editor.getModel();
    this.variableSuggestions = model && settings.suggestVariables ? suggestVariablesIn(model, settings.suggestVariables) : undefined;
  }

  showValue(value: string): void {
    if (this.editor.getValue() !== value) this.editor.setValue(value);
  }

  setReadOnly(readOnly: boolean): void {
    this.editor.updateOptions({ readOnly });
  }

  showProblems(problems: readonly CodeProblem[]): void {
    const model = this.editor.getModel();
    if (!model) return;
    const markers = problems.flatMap((problem) => (problem.position ? [problemMarkerAt(model, problem.message, problem.position)] : []));
    monaco.editor.setModelMarkers(model, ownerOfTheProblems, markers);
  }

  revealPosition(position: CodePosition): void {
    const model = this.editor.getModel();
    if (!model) return;
    const target = model.validatePosition({ lineNumber: position.line, column: position.column });
    this.editor.setPosition(target);
    this.editor.revealPositionInCenterIfOutsideViewport(target);
    this.editor.focus();
  }

  focus(): void {
    this.editor.focus();
  }

  dispose(): void {
    this.contentChangeSubscription.dispose();
    this.variableSuggestions?.dispose();
    this.editor.getModel()?.dispose();
    this.editor.dispose();
  }
}

function problemMarkerAt(model: monaco.editor.ITextModel, message: string, position: CodePosition): monaco.editor.IMarkerData {
  const start = model.validatePosition({ lineNumber: position.line, column: position.column });
  return {
    severity: monaco.MarkerSeverity.Error,
    message,
    startLineNumber: start.lineNumber,
    startColumn: start.column,
    endLineNumber: start.lineNumber,
    endColumn: model.getWordAtPosition(start)?.endColumn ?? start.column,
  };
}
