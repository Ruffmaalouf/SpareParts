const MAX_FILES = 150;

// A browser cannot send the sign-in token with a picture, so files are fetched here and shown from memory.
class ChatMediaStore {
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
      .then((blob) => ({ uri: URL.createObjectURL(blob) }));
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
  file.then(({ uri }) => URL.revokeObjectURL(uri)).catch(() => {});
}

module.exports = { ChatMediaStore };
