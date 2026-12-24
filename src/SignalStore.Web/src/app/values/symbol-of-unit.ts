const symbolsThatDifferFromTheCode: ReadonlyMap<string, string> = new Map([
  ['Cel', '°C'],
  ['m3', 'm³'],
  ['m3/h', 'm³/h'],
  ['1', ''],
]);

export function symbolOfUnit(code: string): string {
  return symbolsThatDifferFromTheCode.get(code) ?? code;
}
