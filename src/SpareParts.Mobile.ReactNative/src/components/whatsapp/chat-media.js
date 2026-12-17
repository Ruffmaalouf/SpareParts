// Photos and files of a chat need the sign-in token. The phone's own picture loader can send it along.
class ChatMediaStore {
  constructor(api) {
    this.api = api;
  }

  async load(messageId) {
    return {
      uri: `${this.api.apiBaseUrl}/api/communications/whatsapp/messages/${messageId}/media`,
      headers: { Authorization: `Bearer ${this.api.token}`, "X-Client-Platform": "mobile" }
    };
  }

  clear() {}
}

module.exports = { ChatMediaStore };
