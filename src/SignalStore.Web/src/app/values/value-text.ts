import type { JsonValue, VariableType } from '@signalstore/client';

const shownDecimals = 8;
const shownDigitsOfAFraction = 12;
const longestText = 300;

type JsonObject = { readonly [name: string]: JsonValue };

export function textOfValue(value: JsonValue, type: VariableType | undefined): string {
  return shortened(wholeTextOf(value, type));
}

export function textOfInstant(instant: string): string {
  const date = new Date(instant);
  return Number.isNaN(date.getTime()) ? instant : `${twoDigits(date.getFullYear(), date.getMonth() + 1, date.getDate()).join('-')} ${twoDigits(date.getHours(), date.getMinutes(), date.getSeconds()).join(':')}`;
}

function wholeTextOf(value: JsonValue, type: VariableType | undefined): string {
  if (typeof value === 'number') return textOfNumber(value);
  if (typeof value === 'string') return type?.kind === 'dateTime' ? textOfInstant(value) : value;
  if (isAnObject(value)) return textOfObject(value, type);
  return JSON.stringify(value);
}

function textOfObject(value: JsonObject, type: VariableType | undefined): string {
  switch (type?.kind) {
    case 'vector3D':
    case 'quaternion':
      return Object.values(value).map((part) => wholeTextOf(part, undefined)).join(', ');
    case 'effectRuns':
      return textOfRuns(value);
    case 'cronJobFirings':
      return typeof value['firedAt'] === 'string' ? `Fired ${textOfInstant(value['firedAt'])}` : 'Never fired';
    default:
      return JSON.stringify(value);
  }
}

function textOfRuns(runs: JsonObject): string {
  const { runCount, lastRunAt } = runs;
  return typeof lastRunAt === 'string' ? `${String(runCount)} ${runCount === 1 ? 'run' : 'runs'}, last ${textOfInstant(lastRunAt)}` : 'Never ran';
}

function textOfNumber(value: number): string {
  return String(Number(Math.abs(value) < 1 ? value.toPrecision(shownDigitsOfAFraction) : value.toFixed(shownDecimals)));
}

function shortened(text: string): string {
  return text.length <= longestText ? text : `${text.slice(0, longestText)}…`;
}

function twoDigits(...parts: readonly number[]): readonly string[] {
  return parts.map((part) => String(part).padStart(2, '0'));
}

function isAnObject(value: JsonValue): value is JsonObject {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}
