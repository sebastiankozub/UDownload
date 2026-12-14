/** Stands in for a server-sent stream in specs; the spec plays the server. */
export class FakeStream {
  onmessage: ((event: MessageEvent) => void) | null = null;
  onerror: (() => void) | null = null;
  closed = false;
  private listeners: Record<string, (event: MessageEvent) => void> = {};

  constructor(readonly url: string) {}

  addEventListener(type: string, listener: (event: MessageEvent) => void) {
    this.listeners[type] = listener;
  }

  close() {
    this.closed = true;
  }

  send(item: unknown) {
    this.onmessage!(new MessageEvent('message', { data: JSON.stringify(item) }));
  }

  /** A named event other than done or failed, e.g. the `link` event of a pasted link. */
  event(type: string, item: unknown) {
    this.listeners[type](new MessageEvent(type, { data: JSON.stringify(item) }));
  }

  done(data = 'complete') {
    this.listeners['done'](new MessageEvent('done', { data }));
  }

  fail(failure: { kind: string; message: string }) {
    this.listeners['failed'](new MessageEvent('failed', { data: JSON.stringify(failure) }));
  }
}
