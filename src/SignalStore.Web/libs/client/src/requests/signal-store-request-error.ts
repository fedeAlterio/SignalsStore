export class SignalStoreRequestError extends Error {
  constructor(readonly status: number, reason: string) {
    super(reason);
    this.name = 'SignalStoreRequestError';
  }
}

export async function readTheRejection(response: Response): Promise<SignalStoreRequestError> {
  const fallback = `The server answered ${response.status} ${response.statusText}`.trim() + '.';
  if (!response.headers.get('content-type')?.includes('json')) {
    await response.body?.cancel();
    return new SignalStoreRequestError(response.status, fallback);
  }

  try {
    const problem = (await response.json()) as { readonly detail?: unknown } | null;
    return new SignalStoreRequestError(response.status, typeof problem?.detail === 'string' ? problem.detail : fallback);
  } catch {
    return new SignalStoreRequestError(response.status, fallback);
  }
}
