import type { Space } from './contracts/spaces.js';
import type { MeasurementUnit } from './contracts/units.js';
import { addressSegment, apiAddressOf, rejectAnAddressThatCannotBeReached } from './requests/addresses.js';
import { ApiRequests } from './requests/api-requests.js';
import { SpaceClient } from './space-client.js';
import { systemClock, type Clock } from './streams/clock.js';
import { defaultReconnectionTimes, type EventStreamSettings, type ReconnectionTimes } from './streams/event-stream-settings.js';

export interface SignalStoreClientOptions {
  readonly address?: string;
  readonly apiPath?: string;
  readonly accessToken?: string;
  readonly fetch?: typeof globalThis.fetch;
  readonly clock?: Clock;
  readonly reconnection?: Partial<ReconnectionTimes>;
}

export class SignalStoreClient {
  private readonly api: ApiRequests;
  private readonly streams: EventStreamSettings;

  constructor(options: SignalStoreClientOptions = {}) {
    const { address = '', apiPath = 'api', accessToken, fetch = (...request) => globalThis.fetch(...request), clock = systemClock, reconnection } = options;
    rejectAnAddressThatCannotBeReached(address);
    this.api = new ApiRequests({ address: apiAddressOf(address, apiPath), accessToken, fetch });
    this.streams = { clock, reconnection: { ...defaultReconnectionTimes, ...reconnection } };
  }

  space(name: string): SpaceClient {
    return new SpaceClient(name, this.api, this.streams);
  }

  async listSpaces(): Promise<readonly Space[]> {
    return (await this.api.sendAndRead<{ spaces: Space[] }>({ method: 'GET', address: 'spaces' })).spaces;
  }

  createSpace(name: string): Promise<Space> {
    return this.api.sendAndRead({ method: 'POST', address: 'spaces', body: { name } });
  }

  async deleteSpace(name: string): Promise<void> {
    return this.api.send({ method: 'DELETE', address: `spaces/${addressSegment(name)}` });
  }

  async listUnits(): Promise<readonly MeasurementUnit[]> {
    return (await this.api.sendAndRead<{ units: MeasurementUnit[] }>({ method: 'GET', address: 'units' })).units;
  }
}
