const minimumWidth = 60;

export function widthsAfterMovingTheEdge(widths: readonly number[], column: number, distance: number): readonly number[] {
  const [left, right] = [widths[column], widths[column + 1]];
  if (left === undefined || right === undefined) return widths;
  const allowed = Math.max(Math.min(0, minimumWidth - left), Math.min(Math.max(0, right - minimumWidth), distance));
  return widths.map((width, index) => (index === column ? left + allowed : index === column + 1 ? right - allowed : width));
}

export function gridTemplateOf(widths: readonly number[]): string {
  const [widthOfTheButtons, ...others] = [...widths].reverse();
  return [...others.reverse().map((width) => `minmax(0, ${width}fr)`), `${widthOfTheButtons}px`].join(' ');
}

export function savedWidthsIn(text: string | null, numberOfColumns: number): readonly number[] | undefined {
  try {
    const saved: unknown = JSON.parse(text ?? 'null');
    return Array.isArray(saved) && saved.length === numberOfColumns && saved.every((width) => Number.isFinite(width) && width > 0) ? saved : undefined;
  } catch {
    return undefined;
  }
}
