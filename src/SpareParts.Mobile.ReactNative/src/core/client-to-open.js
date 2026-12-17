// The app's navigation only knows screen names. A screen that wants to open one client leaves it here,
// and the Client Workspace takes it when it appears.
let waiting = null;

function leaveClientToOpen(client) {
  waiting = client;
}

function takeClientToOpen() {
  const client = waiting;
  waiting = null;
  return client;
}

module.exports = { leaveClientToOpen, takeClientToOpen };
