import { useCallback, useEffect, useMemo, useRef, useState } from "../../core/react-runtime.js";

const SPEEDS = [1, 1.5, 2];
const IDLE = { id: null, isPlaying: false, position: 0, length: 0, error: "" };

// One voice note plays at a time, for the whole screen.
export function useVoicePlayer(store) {
  const [state, setState] = useState(IDLE);
  const [speed, setSpeed] = useState(1);
  const audio = useRef(null);
  const current = useRef(null);

  const stop = useCallback(() => {
    current.current = null;
    audio.current?.pause();
    setState(IDLE);
  }, []);

  useEffect(() => {
    const player = new Audio();
    audio.current = player;
    const follow = () => setState((value) => value.id === null ? value : {
      ...value,
      isPlaying: !player.paused && !player.ended,
      position: player.currentTime,
      length: Number.isFinite(player.duration) && player.duration > 0 ? player.duration : value.length
    });
    const finish = () => setState(IDLE);
    const events = ["timeupdate", "play", "pause", "durationchange", "seeked"];
    events.forEach((name) => player.addEventListener(name, follow));
    player.addEventListener("ended", finish);
    return () => {
      events.forEach((name) => player.removeEventListener(name, follow));
      player.removeEventListener("ended", finish);
      player.pause();
      player.removeAttribute("src");
      audio.current = null;
    };
  }, []);

  useEffect(() => {
    if (audio.current) {
      audio.current.defaultPlaybackRate = speed;
      audio.current.playbackRate = speed;
    }
  }, [speed]);

  const play = useCallback(async (message, from = 0) => {
    const player = audio.current;
    current.current = message.id;
    player.pause();
    setState({ ...IDLE, id: message.id, isPlaying: true, position: from, length: message.mediaDurationSeconds || 0 });
    try {
      const { url } = await store.load(message.id);
      if (current.current !== message.id) return;
      player.src = url;
      if (from > 0) player.currentTime = from;
      await player.play();
    } catch (failure) {
      if (current.current !== message.id || failure.name === "AbortError") return;
      setState({
        ...IDLE,
        id: message.id,
        error: failure.name === "NotSupportedError"
          ? "This browser cannot play WhatsApp voice notes. Try Chrome or Edge."
          : "Could not play this voice note. Try again."
      });
    }
  }, [store]);

  const toggle = useCallback((message) => {
    const player = audio.current;
    if (current.current !== message.id || !player.src || player.error) {
      play(message);
    } else if (player.ended) {
      play(message);
    } else if (player.paused) {
      player.play().catch(() => {});
    } else {
      player.pause();
    }
  }, [play]);

  const seek = useCallback((message, part) => {
    const player = audio.current;
    const isLoaded = current.current === message.id && player.src;
    const length = isLoaded && Number.isFinite(player.duration) && player.duration > 0
      ? player.duration
      : message.mediaDurationSeconds || 0;
    const target = Math.max(0, Math.min(1, part)) * length;
    if (isLoaded) {
      player.currentTime = target;
      if (player.paused) player.play().catch(() => {});
    } else {
      play(message, target);
    }
  }, [play]);

  const nextSpeed = useCallback(() => {
    setSpeed((value) => SPEEDS[(SPEEDS.indexOf(value) + 1) % SPEEDS.length]);
  }, []);

  return useMemo(() => ({ state, speed, toggle, seek, nextSpeed, stop }), [state, speed, toggle, seek, nextSpeed, stop]);
}
