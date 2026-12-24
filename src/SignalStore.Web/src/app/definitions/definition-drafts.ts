import type { ComputedScript, EffectPacing, EffectScript, JsonValue, ScriptOfAFunction, VariableDefinition, VariableSemantics, VariableType } from '@signalstore/client';
import { readDraft, readJson, startDraftOf } from '../values/value-draft';
import { isTheNameOfANumber } from '../values/variable-types';
import { problems, problemsOf, read, type Reading } from './reading';
import { newTypeDraft, readType, typeDraftOf, type TypeDraft } from './type-draft';

export type DefinitionField = 'type' | 'startValue' | 'source' | 'dependsOn' | 'function' | 'arguments' | 'window' | 'expression';
export type DefinitionReading = Reading<VariableDefinition, DefinitionField>;

export interface PlainDraft {
  readonly type: TypeDraft;
  readonly semantics: VariableSemantics | undefined;
  readonly startValue: string;
}

export interface ScriptDraft {
  readonly from: 'inline' | 'function';
  readonly source: string;
  readonly functionName: string | undefined;
  readonly functionArguments: string;
}

export interface ComputedDraft {
  readonly script: ScriptDraft;
  readonly type: TypeDraft;
  readonly semantics: VariableSemantics | undefined;
}

export interface EffectDraft {
  readonly script: ScriptDraft;
  readonly dependsOn: readonly string[];
  readonly start: 'immediate' | 'atTheFirstChange';
  readonly pacing: EffectPacing['kind'];
  readonly window: string;
  readonly edges: (EffectPacing & { readonly kind: 'throttled' })['edges'];
}

export interface CronJobDraft {
  readonly expression: string;
  readonly recovery: 'skipMissed' | 'fireLatestMissed';
}

const newScript: ScriptDraft = { from: 'inline', source: '', functionName: undefined, functionArguments: '[]' };

export const newPlainDraft: PlainDraft = { type: newTypeDraft, semantics: undefined, startValue: startDraftOf({ kind: 'float' }) };

export function computedDraftOf(definition: VariableDefinition | undefined): ComputedDraft {
  if (definition?.kind !== 'computed') return { script: newScript, type: newTypeDraft, semantics: undefined };
  const { script, semantics } = definition;
  return { script: scriptDraftOf(script), type: typeDraftOf(script.kind === 'inline' ? script.type : undefined), semantics: semantics ?? undefined };
}

export function effectDraftOf(definition: VariableDefinition | undefined): EffectDraft {
  const draft: EffectDraft = { script: newScript, dependsOn: [], start: 'immediate', pacing: 'none', window: '00:00:01', edges: 'leadingAndTrailing' };
  if (definition?.kind !== 'effect') return draft;
  const { script, start, pacing } = definition;
  return {
    ...draft,
    script: scriptDraftOf(script),
    ...(script.kind === 'inline' ? { dependsOn: script.dependsOn } : {}),
    ...(start === undefined ? {} : { start }),
    pacing: pacing?.kind ?? 'none',
    ...(pacing && pacing.kind !== 'none' ? { window: pacing.window } : {}),
    ...(pacing?.kind === 'throttled' ? { edges: pacing.edges } : {}),
  };
}

export function cronJobDraftOf(definition: VariableDefinition | undefined): CronJobDraft {
  return definition?.kind === 'cronJob' ? { expression: definition.expression, recovery: definition.recovery ?? 'skipMissed' } : { expression: '0 * * * *', recovery: 'skipMissed' };
}

export function readPlain({ type, semantics, startValue }: PlainDraft): DefinitionReading {
  const readingOfTheType = readType(type);
  if (readingOfTheType.kind === 'problems') return readingOfTheType;
  const start = readDraft(startValue, readingOfTheType.result);
  return start.kind === 'problem' ? problems({ startValue: start.problem }) : read({ kind: 'plain', type: readingOfTheType.result, startValue: start.value, ...semanticsFor(readingOfTheType.result, semantics) });
}

export function readComputed({ script, type, semantics }: ComputedDraft): DefinitionReading {
  if (script.from === 'function') return withTheScript(readFunction(script), (ofAFunction) => ({ kind: 'computed', script: ofAFunction, ...semanticsProperty(semantics) }));
  const readingOfTheType = readType(type);
  const missing = { ...problemsOf(readingOfTheType), ...problemsOfTheSource(script) };
  if (readingOfTheType.kind === 'problems' || Object.keys(missing).length > 0) return problems(missing);
  const inline: ComputedScript = { kind: 'inline', type: readingOfTheType.result, source: script.source };
  return read({ kind: 'computed', script: inline, ...semanticsFor(inline.type, semantics) });
}

export function readEffect({ script, dependsOn, start, pacing, window, edges }: EffectDraft): DefinitionReading {
  const readingOfThePacing = readPacing(pacing, window, edges);
  const readingOfTheScript: Reading<EffectScript, DefinitionField> = script.from === 'function' ? readFunction(script) : readInlineEffect(script, dependsOn);
  return readingOfThePacing.kind === 'problems'
    ? problems({ ...problemsOf(readingOfTheScript), ...readingOfThePacing.problems })
    : withTheScript(readingOfTheScript, (readScript) => ({ kind: 'effect', script: readScript, start, pacing: readingOfThePacing.result }));
}

export function readCronJob({ expression, recovery }: CronJobDraft): DefinitionReading {
  return expression.trim() === '' ? problems({ expression: 'Write when it fires, such as 0 * * * * for every hour.' }) : read({ kind: 'cronJob', expression: expression.trim(), recovery });
}

function scriptDraftOf(script: ComputedScript | EffectScript): ScriptDraft {
  return script.kind === 'inline'
    ? { ...newScript, source: script.source }
    : { ...newScript, from: 'function', functionName: script.name, functionArguments: JSON.stringify(script.arguments) };
}

function readInlineEffect(script: ScriptDraft, dependsOn: readonly string[]): Reading<EffectScript, DefinitionField> {
  const missing = { ...problemsOfTheSource(script), ...(dependsOn.length === 0 ? { dependsOn: 'Choose at least one variable that makes it run.' } : {}) };
  return Object.keys(missing).length > 0 ? problems(missing) : read({ kind: 'inline', source: script.source, dependsOn });
}

function readFunction({ functionName, functionArguments }: ScriptDraft): Reading<ScriptOfAFunction, DefinitionField> {
  const written = readJson(functionArguments);
  const missing = {
    ...(functionName === undefined ? { function: 'Choose a function.' } : {}),
    ...(written.kind === 'value' && Array.isArray(written.value) ? {} : { arguments: 'Write the arguments as a JSON array, such as [80, "high"].' }),
  };
  return functionName === undefined || written.kind === 'problem' || !Array.isArray(written.value)
    ? problems(missing)
    : read({ kind: 'function', name: functionName, arguments: written.value as readonly JsonValue[] });
}

function readPacing(kind: EffectPacing['kind'], window: string, edges: EffectDraft['edges']): Reading<EffectPacing, DefinitionField> {
  if (kind === 'none') return read({ kind });
  const duration = readDraft(window, { kind: 'timeSpan' });
  if (duration.kind === 'problem') return problems({ window: duration.problem });
  return read(kind === 'throttled' ? { kind, window: window.trim(), edges } : { kind, window: window.trim() });
}

function withTheScript<TScript>(reading: Reading<TScript, DefinitionField>, definition: (script: TScript) => VariableDefinition): DefinitionReading {
  return reading.kind === 'problems' ? reading : read(definition(reading.result));
}

function problemsOfTheSource({ source }: ScriptDraft): { readonly source?: string } {
  return source.trim() === '' ? { source: 'Write the script.' } : {};
}

function semanticsFor(type: VariableType, semantics: VariableSemantics | undefined) {
  return isTheNameOfANumber(type.kind) ? semanticsProperty(semantics) : {};
}

function semanticsProperty(semantics: VariableSemantics | undefined) {
  return semantics === undefined ? {} : { semantics };
}
