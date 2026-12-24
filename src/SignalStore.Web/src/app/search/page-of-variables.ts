import type { FoundNamespaces, LiveValue, LiveVariablesPageEvent, Variable } from '@signalstore/client';

export interface PageOfVariables {
  readonly total: number | undefined;
  readonly namespaces: FoundNamespaces | undefined;
  readonly variables: readonly Variable[] | undefined;
}

export const pageNotReceivedYet: PageOfVariables = { total: undefined, namespaces: undefined, variables: undefined };

export function withThePageEvent(page: PageOfVariables, event: LiveVariablesPageEvent): PageOfVariables {
  switch (event.kind) {
    case 'total':
      return { ...page, total: event.total };
    case 'namespaces':
      return { ...page, namespaces: { total: event.total, namespaces: event.namespaces } };
    case 'page':
      return { ...page, variables: event.variables };
    case 'changed':
      return { ...page, variables: withTheChanges(page.variables ?? [], event) };
  }
}

export function numberFoundIn({ total, namespaces }: PageOfVariables): number | undefined {
  return total === undefined || namespaces === undefined ? undefined : total + namespaces.total;
}

export function numberOfPages({ total, namespaces }: PageOfVariables, rowsPerPage: number): number | undefined {
  return total === undefined || namespaces === undefined ? undefined : Math.max(1, Math.ceil(Math.max(total, namespaces.total) / rowsPerPage));
}

export function withTheLiveValue({ error: _, ...variable }: Variable, live: LiveValue): Variable {
  return { ...variable, value: live.value, valueChangedAt: live.changedAt, ...(live.error === undefined ? {} : { error: live.error }) };
}

function withTheChanges(variables: readonly Variable[], { variables: changed, redefined, removed }: LiveVariablesPageEvent & { readonly kind: 'changed' }): readonly Variable[] {
  const [redefinedByPath, changedByPath] = [byPath(redefined), byPath(changed)];
  return variables
    .filter(({ path }) => !removed.includes(path))
    .map((variable) => redefinedByPath.get(variable.path) ?? variable)
    .map((variable) => {
      const live = changedByPath.get(variable.path);
      return live === undefined ? variable : withTheLiveValue(variable, live);
    });
}

function byPath<TItem extends { readonly path: string }>(items: readonly TItem[]): ReadonlyMap<string, TItem> {
  return new Map(items.map((item) => [item.path, item]));
}
