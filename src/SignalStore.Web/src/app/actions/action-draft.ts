import { isVariablePath, type Action, type ActionDefinition, type NewAction } from '@signalstore/client';
import { problems, read, type Problems, type Reading } from '../definitions/reading';

export type ActionField = 'name' | 'parameters' | 'condition' | 'source';
export type ActionParameter = NonNullable<ActionDefinition['parameters']>[number];

export interface ActionDraft {
  readonly name: string;
  readonly parameters: readonly ActionParameter[];
  readonly runs: 'always' | 'onlyWhen';
  readonly condition: string;
  readonly rejectionMessage: string;
  readonly coalescing: NonNullable<ActionDefinition['coalescing']>;
  readonly source: string;
}

const nameOfAnAction = /^[\p{L}_][\p{L}\p{Nd}_]{0,199}$/u;

const newActionDraft: ActionDraft = { name: '', parameters: [], runs: 'always', condition: '', rejectionMessage: '', coalescing: 'everyInvocationRuns', source: '' };

export function actionDraftOf(action: Action | undefined): ActionDraft {
  if (action === undefined) return newActionDraft;
  const { source, parameters, guard, coalescing } = action.definition;
  return {
    name: action.name,
    parameters: parameters ?? [],
    runs: guard === undefined ? 'always' : 'onlyWhen',
    condition: guard?.condition ?? '',
    rejectionMessage: guard?.rejectionMessage ?? '',
    coalescing: coalescing ?? 'everyInvocationRuns',
    source,
  };
}

export function readAction(draft: ActionDraft): Reading<NewAction, ActionField> {
  const found = problemsIn(draft);
  if (Object.keys(found).length > 0) return problems(found);
  const { name, source, parameters, coalescing } = draft;
  return read({ name: name.trim(), definition: { source, parameters, ...guardOf(draft), coalescing } });
}

function guardOf({ runs, condition, rejectionMessage }: ActionDraft): Pick<ActionDefinition, 'guard'> {
  if (runs === 'always') return {};
  return { guard: { condition, ...(rejectionMessage.trim() === '' ? {} : { rejectionMessage }) } };
}

function problemsIn({ name, parameters, runs, condition, source }: ActionDraft): Problems<ActionField> {
  const problemOfTheParameters = problemOfTheNames(parameters.map((parameter) => parameter.name));
  return {
    ...(nameOfAnAction.test(name.trim()) ? {} : { name: 'Write a name of letters, digits and underscores that does not start with a digit.' }),
    ...(problemOfTheParameters === undefined ? {} : { parameters: problemOfTheParameters }),
    ...(runs === 'onlyWhen' && condition.trim() === '' ? { condition: 'Write the condition.' } : {}),
    ...(source.trim() === '' ? { source: 'Write the script.' } : {}),
  };
}

function problemOfTheNames(namesOfTheParameters: readonly string[]): string | undefined {
  if (!namesOfTheParameters.every(isTheNameOfAParameter)) return 'Each parameter needs a name of letters, digits and underscores that starts with a lowercase letter.';
  const repeated = namesOfTheParameters.find((name, index) => namesOfTheParameters.indexOf(name) !== index);
  return repeated === undefined ? undefined : `The parameter ${repeated} appears more than once.`;
}

function isTheNameOfAParameter(name: string): boolean {
  return isVariablePath(name) && !name.includes('.');
}
