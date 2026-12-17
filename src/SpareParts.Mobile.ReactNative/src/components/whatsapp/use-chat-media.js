const React = require("react");

const { useCallback, useEffect, useState } = React;

function useChatMedia(store, message) {
  const [state, setState] = useState({ source: null, failed: false });
  const isStored = message.mediaStatus === "Stored";

  useEffect(() => {
    let cancelled = false;
    setState({ source: null, failed: false });
    if (!isStored) return undefined;
    store.load(message.id)
      .then((source) => { if (!cancelled) setState({ source, failed: false }); })
      .catch(() => { if (!cancelled) setState({ source: null, failed: true }); });
    return () => { cancelled = true; };
  }, [store, message.id, isStored]);

  const onError = useCallback(() => setState({ source: null, failed: true }), []);
  return message.localUri
    ? { source: { uri: message.localUri }, failed: false, onError }
    : { source: state.source, failed: state.failed || message.mediaStatus === "Failed", onError };
}

module.exports = { useChatMedia };
