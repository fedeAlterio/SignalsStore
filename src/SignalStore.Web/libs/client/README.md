# SignalStore client for TypeScript

Reads, writes and follows the live variables of a SignalStore server, in browsers and in Node.

```ts
import { SignalStoreClient } from '@signalstore/client';

const home = new SignalStoreClient({ address: 'http://localhost:8080', accessToken }).space('home');

const stop = home.subscribe('kitchen.temperature', value => console.log(value));

await home.writeValue('kitchen.temperature', 21.5);

stop();
```

The current value comes first, then each change. After a lost connection the stream opens again by itself.
