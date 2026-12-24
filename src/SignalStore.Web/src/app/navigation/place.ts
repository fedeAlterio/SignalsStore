export type SpaceView = 'variables' | 'actions' | 'functions';

export type Place = { readonly kind: 'allSpaces' } | { readonly kind: 'space'; readonly name: string; readonly view: SpaceView };

export const allSpaces: Place = { kind: 'allSpaces' };

export const spaceViews: readonly { readonly view: SpaceView; readonly label: string }[] = [
  { view: 'variables', label: 'Variables' },
  { view: 'actions', label: 'Actions' },
  { view: 'functions', label: 'Functions' },
];

const firstView: SpaceView = 'variables';

export function placeInTheSpace(name: string, view: SpaceView = firstView): Place {
  return { kind: 'space', name, view };
}

export function placeInTheQuery(query: string): Place {
  const parameters = new URLSearchParams(query);
  const name = parameters.get('space');
  return name === null || name === '' ? allSpaces : placeInTheSpace(name, spaceViews.find(({ view }) => view === parameters.get('view'))?.view);
}

export function queryOf(place: Place): string {
  if (place.kind === 'allSpaces') return '';
  return `?${new URLSearchParams({ space: place.name, ...(place.view === firstView ? {} : { view: place.view }) })}`;
}

export function areTheSamePlace(place: Place, other: Place): boolean {
  return queryOf(place) === queryOf(other);
}
