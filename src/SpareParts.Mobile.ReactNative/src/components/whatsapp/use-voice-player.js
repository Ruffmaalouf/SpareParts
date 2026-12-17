const React = require("react");
const { openSound } = require("./chat-device");

const { useCallback, useEffect, useMemo, useRef, useState } = React;
const SPEEDS = [1, 1.5, 2];
const IDLE = { id: null, isPlaying: false, position: 0, length: 0, error: "" };

// One voice note plays at a time, for the whole screen.
function useVoicePlayer(store, t) {
  const [state, setState] = useState(IDLE);
  const [speed, setSpeed] = useState(1);
  const sound = useRef(null);
  const current = useRef(null);
  const speedRef = useRef(1);

  const close = useCallback(() => {
    current.current = null;
    if (sound.current) sound.current.close();
    sound.current = null;
  }, []);

  const stop = useCallback(() => {
    close();
    setState(IDLE);
  }, [close]);

  useEffect(() => close, [close]);

  const play = useCallback(async (message, from = 0) => {
    close();
    const turn = {};
    current.current = turn;
    setState({ ...IDLE, id: message.id, isPlaying: true, position: from, length: message.mediaDurationSeconds || 0 });
    try {
      const source = await store.load(message.id);
      if (current.current !== turn) return;
      const opened = await openSound(source, {
        from,
        speed: speedRef.current,
        onStatus: (status) => {
          if (current.current === turn) setState((value) => ({ ...value, ...status, length: status.length || value.length }));
        },
        onEnd: () => { if (current.current === turn) stop(); }
      });
      if (current.current !== turn) {
        opened.close();
        return;
      }

      sound.current = opened;
      opened.setSpeed(speedRef.current);
    } catch {
      if (current.current !== turn) return;
      close();
      setState({ ...IDLE, id: message.id, error: t("whatsapp.voiceError", "Could not play this voice note. Try again.") });
    }
  }, [close, stop, store, t]);

  const toggle = useCallback((message) => {
    const isLoading = state.isPlaying && !sound.current;
    if (state.id !== message.id || (!isLoading && !sound.current)) play(message);
    else if (isLoading) stop();
    else if (state.isPlaying) sound.current.pause();
    else sound.current.play();
  }, [play, stop, state.id, state.isPlaying]);

  const seek = useCallback((message, part) => {
    const isOpen = state.id === message.id && sound.current;
    const target = Math.max(0, Math.min(1, part)) * ((isOpen && state.length) || message.mediaDurationSeconds || 0);
    if (!isOpen) {
      play(message, target);
      return;
    }

    sound.current.seek(target);
    if (!state.isPlaying) sound.current.play();
  }, [play, state.id, state.isPlaying, state.length]);

  const nextSpeed = useCallback(() => {
    const next = SPEEDS[(SPEEDS.indexOf(speedRef.current) + 1) % SPEEDS.length];
    speedRef.current = next;
    setSpeed(next);
    if (sound.current) sound.current.setSpeed(next);
  }, []);

  return useMemo(() => ({ state, speed, toggle, seek, nextSpeed, stop }), [state, speed, toggle, seek, nextSpeed, stop]);
}

module.exports = { useVoicePlayer };
