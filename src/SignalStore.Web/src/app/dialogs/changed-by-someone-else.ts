export function changedBySomeoneElse(whatChanged: string): Error {
  return new Error(`Someone else changed this ${whatChanged} after you opened it. Copy what you wrote, then open it again to see the new version.`);
}
