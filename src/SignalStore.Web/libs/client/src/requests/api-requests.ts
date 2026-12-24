import { readTheRejection } from './signal-store-request-error.js';

export interface ApiRequestsOptions {
  readonly address: string;
  readonly accessToken: string | undefined;
  readonly fetch: typeof globalThis.fetch;
}

export interface ApiRequest {
  readonly method: 'GET' | 'POST' | 'PUT' | 'DELETE';
  readonly address: string;
  readonly body?: unknown;
  readonly signal?: AbortSignal | undefined;
}

export class ApiRequests {
  constructor(private readonly options: ApiRequestsOptions) {}

  async sendAndRead<TAnswer>(request: ApiRequest): Promise<TAnswer> {
    return (await (await this.sendOrThrowTheRejection(request)).json()) as TAnswer;
  }

  async send(request: ApiRequest): Promise<void> {
    await (await this.sendOrThrowTheRejection(request)).body?.cancel();
  }

  open({ method, address, body, signal }: ApiRequest): Promise<Response> {
    const { fetch, address: apiAddress } = this.options;
    return fetch(`${apiAddress}/${address}`, {
      method,
      headers: this.headersFor(body),
      ...(body === undefined ? {} : { body: JSON.stringify(body) }),
      ...(signal === undefined ? {} : { signal }),
    });
  }

  private async sendOrThrowTheRejection(request: ApiRequest): Promise<Response> {
    const response = await this.open(request);
    if (!response.ok) throw await readTheRejection(response);
    return response;
  }

  private headersFor(body: unknown): Record<string, string> {
    return {
      ...(body === undefined ? {} : { 'content-type': 'application/json' }),
      ...(this.options.accessToken === undefined ? {} : { authorization: `Bearer ${this.options.accessToken}` }),
    };
  }
}
