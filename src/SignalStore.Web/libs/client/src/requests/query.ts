export type QueryParameters = Readonly<Record<string, string | number | readonly string[] | undefined>>;

export function withTheQuery(address: string, parameters: QueryParameters): string {
  const query = new URLSearchParams(
    Object.entries(parameters).flatMap(([name, value]) => [value ?? []].flat().map((single) => [name, String(single)])),
  ).toString();
  return query.length === 0 ? address : `${address}?${query}`;
}
