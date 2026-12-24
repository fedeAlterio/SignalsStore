export type ValuesPersistencePolicy = { readonly kind: 'onEveryChange' | 'onlyOnDeactivation' } | { readonly kind: 'everyInterval'; readonly interval: string };

export interface ValuesPersistenceInUse {
  readonly policy: ValuesPersistencePolicy;
  readonly chosenByNamespace: string | null;
}
