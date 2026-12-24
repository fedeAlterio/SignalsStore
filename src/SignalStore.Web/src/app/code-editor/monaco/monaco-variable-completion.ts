import * as monaco from 'monaco-editor/editor/editor.api';
import type { SuggestVariables } from '../code-editor-types';
import { asWrittenInAScript, variableNameBefore } from '../variable-name-before';
import { csharpLanguageId } from './monaco-csharp-language';

const noSuggestions: monaco.languages.CompletionList = { suggestions: [] };
const suggestVariablesByModel = new Map<string, SuggestVariables>();

export function registerVariableCompletion(): void {
  monaco.languages.registerCompletionItemProvider(csharpLanguageId, { triggerCharacters: ['.'], provideCompletionItems });
}

export function suggestVariablesIn(model: monaco.editor.ITextModel, suggestVariables: SuggestVariables): monaco.IDisposable {
  const address = model.uri.toString();
  suggestVariablesByModel.set(address, suggestVariables);
  return { dispose: () => suggestVariablesByModel.delete(address) };
}

async function provideCompletionItems(model: monaco.editor.ITextModel, position: monaco.Position): Promise<monaco.languages.CompletionList> {
  const suggestVariables = suggestVariablesByModel.get(model.uri.toString());
  if (suggestVariables === undefined) return noSuggestions;
  const written = variableNameBefore(model.getLineContent(position.lineNumber).slice(0, position.column - 1));
  try {
    const paths = await suggestVariables(written.path);
    return { incomplete: true, suggestions: paths.map((path, index) => suggestionOf(path, index, position, written.length)) };
  } catch (error) {
    console.warn('No variables could be suggested.', error);
    return noSuggestions;
  }
}

function suggestionOf(path: string, index: number, { lineNumber, column }: monaco.Position, lengthToReplace: number): monaco.languages.CompletionItem {
  return {
    label: path,
    kind: monaco.languages.CompletionItemKind.Variable,
    insertText: asWrittenInAScript(path),
    filterText: asWrittenInAScript(path),
    sortText: String(index).padStart(4, '0'),
    range: new monaco.Range(lineNumber, column - lengthToReplace, lineNumber, column),
  };
}
