import type { MonacoCodeEditor, MonacoCodeEditorSettings } from './monaco-code-editor';

type MonacoCodeEditorModule = typeof import('./monaco-code-editor');

const monacoStylesheet = 'monaco-editor.css';

let monacoCodeEditorModuleWithStylesheet: Promise<MonacoCodeEditorModule> | undefined;

export async function createMonacoCodeEditor(
  host: HTMLElement,
  settings: MonacoCodeEditorSettings,
  onValueChanged: (value: string) => void
): Promise<MonacoCodeEditor> {
  const { MonacoCodeEditor } = await loadMonacoCodeEditorModuleWithStylesheet();
  return new MonacoCodeEditor(host, settings, onValueChanged);
}

function loadMonacoCodeEditorModuleWithStylesheet(): Promise<MonacoCodeEditorModule> {
  monacoCodeEditorModuleWithStylesheet ??= Promise.all([import('./monaco-code-editor'), linkMonacoStylesheet()])
    .then(([module]) => module)
    .catch((error: unknown) => {
      monacoCodeEditorModuleWithStylesheet = undefined;
      throw error;
    });
  return monacoCodeEditorModuleWithStylesheet;
}

function linkMonacoStylesheet(): Promise<void> {
  return new Promise((resolve, reject) => {
    const link = document.createElement('link');
    link.rel = 'stylesheet';
    link.href = new URL(monacoStylesheet, document.baseURI).href;
    link.onload = () => resolve();
    link.onerror = () => {
      link.remove();
      reject(new Error(`${monacoStylesheet} could not be loaded`));
    };
    document.head.appendChild(link);
  });
}
