// onStatus gets { isPlaying, position, length } in seconds; onEnd is called once when the sound is over.
async function openSound(source, { from, speed, onStatus, onEnd }) {
  const player = new Audio(source.uri);
  player.defaultPlaybackRate = speed;
  player.playbackRate = speed;
  if (from > 0) player.currentTime = from;
  const follow = () => onStatus({
    isPlaying: !player.paused && !player.ended,
    position: player.currentTime,
    length: Number.isFinite(player.duration) ? player.duration : 0
  });
  ["timeupdate", "play", "pause", "durationchange", "seeked"].forEach((name) => { player[`on${name}`] = follow; });
  player.onended = onEnd;
  await player.play();
  return {
    play: () => player.play().catch(() => {}),
    pause: () => player.pause(),
    seek: (seconds) => { player.currentTime = seconds; },
    setSpeed: (value) => { player.playbackRate = value; },
    close: () => {
      player.onended = null;
      player.pause();
      player.removeAttribute("src");
    }
  };
}

// The browser shows its own download, so there is nothing more to tell.
async function saveFile(source, fileName) {
  const link = document.createElement("a");
  link.href = source.uri;
  link.download = fileName;
  document.body.append(link);
  link.click();
  link.remove();
  return false;
}

module.exports = { openSound, saveFile };
