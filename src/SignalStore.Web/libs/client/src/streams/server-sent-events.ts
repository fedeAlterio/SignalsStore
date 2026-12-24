export interface ServerSentEvent {
  readonly type: string;
  readonly data: string;
}

const lineEnd = /\r\n|\n|\r(?!$)/;

export class ServerSentEventParser {
  private readonly decoder = new TextDecoder();
  private unfinishedLine = '';
  private type = 'message';
  private data: string[] = [];

  read(bytes: Uint8Array): ServerSentEvent[] {
    const lines = (this.unfinishedLine + this.decoder.decode(bytes, { stream: true })).split(lineEnd);
    this.unfinishedLine = lines.pop() ?? '';
    return lines.flatMap((line) => this.readTheLine(line));
  }

  private readTheLine(line: string): ServerSentEvent[] {
    if (line === '') return this.finishTheEvent();
    const [, field, value = ''] = /^([^:]*)(?:: ?(.*))?$/s.exec(line) ?? [];
    if (field === 'event') this.type = value;
    if (field === 'data') this.data.push(value);
    return [];
  }

  private finishTheEvent(): ServerSentEvent[] {
    const events = this.data.length === 0 ? [] : [{ type: this.type, data: this.data.join('\n') }];
    this.type = 'message';
    this.data = [];
    return events;
  }
}
