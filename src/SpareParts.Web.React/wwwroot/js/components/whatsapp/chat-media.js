import { useEffect, useState } from "../../core/react-runtime.js";

// Photos and voice notes need the sign-in token, so they are fetched here and shown from memory.
const MAX_FILES = 150;

export class ChatMediaStore {
  constructor(api) {
    this.api = api;
    this.files = new Map();
  }

  load(messageId) {
    const known = this.files.get(messageId);
    if (known) {
      this.files.delete(messageId);
      this.files.set(messageId, known);
      return known;
    }

    const file = this.api.requestResponse(`/api/communications/whatsapp/messages/${messageId}/media`)
      .then((response) => response.blob())
      .then((blob) => ({ url: URL.createObjectURL(blob), type: blob.type }));
    file.catch(() => this.files.delete(messageId));
    this.files.set(messageId, file);
    if (this.files.size > MAX_FILES) {
      const [oldestId, oldest] = this.files.entries().next().value;
      this.files.delete(oldestId);
      release(oldest);
    }

    return file;
  }

  clear() {
    this.files.forEach(release);
    this.files.clear();
  }
}

function release(file) {
  file.then(({ url }) => URL.revokeObjectURL(url)).catch(() => {});
}

export function useChatMedia(store, message) {
  const [state, setState] = useState({ url: null, failed: false });
  const isStored = message?.mediaStatus === "Stored";
  const localUrl = message?.localUrl || null;

  useEffect(() => {
    let cancelled = false;
    setState({ url: null, failed: false });
    if (!isStored || localUrl) return undefined;
    store.load(message.id)
      .then(({ url }) => { if (!cancelled) setState({ url, failed: false }); })
      .catch(() => { if (!cancelled) setState({ url: null, failed: true }); });
    return () => { cancelled = true; };
  }, [store, message?.id, isStored, localUrl]);

  return localUrl ? { url: localUrl, failed: false } : state;
}
