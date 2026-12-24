import { SharedValueStream, type OpenValueStream } from './shared-value-stream.js';
import { tellTheState, type VariableListener } from './variable-listener.js';
import { isVariablePath } from './variable-path.js';

export class ValueSubscriptions {
  private streams: SharedValueStream[] = [];

  constructor(private readonly open: OpenValueStream) {}

  subscribe(path: string, listener: VariableListener): () => void {
    if (!isVariablePath(path)) return refuse(path, listener);
    const stream = this.streamFor(path);
    stream.add(path, listener);
    return () => stream.remove(path, listener);
  }

  close(): void {
    for (const stream of this.streams) stream.close();
    this.streams = [];
  }

  private streamFor(path: string): SharedValueStream {
    return this.streams.find((stream) => stream.hasListenersOf(path)) ?? this.streams.find((stream) => stream.hasRoom()) ?? this.addAStream();
  }

  private addAStream(): SharedValueStream {
    const stream = new SharedValueStream(this.open);
    this.streams.push(stream);
    return stream;
  }
}

function refuse(path: string, listener: VariableListener): () => void {
  let isListening = true;
  queueMicrotask(() => {
    if (isListening) tellTheState(listener, { kind: 'failed', error: new Error(`'${path}' is not the path of a variable.`) });
  });
  return () => {
    isListening = false;
  };
}
