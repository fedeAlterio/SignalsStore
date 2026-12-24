const namesThatChangeAnAddress: readonly string[] = ['', '.', '..'];

export function addressSegment(name: string): string {
  if (namesThatChangeAnAddress.includes(name)) throw new Error(`'${name}' is not a name.`);
  return encodeURIComponent(name);
}

export function apiAddressOf(address: string, apiPath: string): string {
  const path = apiPath.split('/').filter((part) => part !== '').join('/');
  return [withoutSlashesAtTheEnd(address), ...(path === '' ? [] : [path])].join('/');
}

export function rejectAnAddressThatCannotBeReached(address: string): void {
  if (!URL.canParse(address, globalThis.location?.href)) throw new Error(`'${address}' is not the address of a server: outside a page a complete address is required, such as http://localhost:8080.`);
}

function withoutSlashesAtTheEnd(address: string): string {
  return address.endsWith('/') ? withoutSlashesAtTheEnd(address.slice(0, -1)) : address;
}
