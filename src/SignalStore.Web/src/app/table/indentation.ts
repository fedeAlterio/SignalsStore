const paddingOfARow = 12;
const widthOfALevel = 18;
const widthOfTheArrowOfANamespace = 21;

export function indentationOf(depth: number): number {
  return paddingOfARow + depth * widthOfALevel;
}

export function indentationWithoutAnArrow(depth: number): number {
  return indentationOf(depth) + widthOfTheArrowOfANamespace;
}
