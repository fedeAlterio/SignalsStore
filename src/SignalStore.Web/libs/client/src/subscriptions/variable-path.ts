const maximumDepth = 8;
const identifier = /^[\p{L}_][\p{L}\p{Nd}_]{0,99}$/u;
const lowercaseStart = /^\p{Ll}/u;
const characterOutsideTheBasicPlane = /[\u{10000}-\u{10FFFF}]/u;

export function isVariablePath(text: string): boolean {
  const segments = text.split('.');
  return segments.length <= maximumDepth && lowercaseStart.test(text) && !characterOutsideTheBasicPlane.test(text) && segments.every((segment) => identifier.test(segment));
}
