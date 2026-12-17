const AsyncStorage = require("@react-native-async-storage/async-storage").default;
const { createAudioPlayer, setAudioModeAsync } = require("expo-audio");
const { Directory, File, Paths } = require("expo-file-system");
const Sharing = require("expo-sharing");
const { Platform } = require("react-native");
const { oggToCaf, soundEnding } = require("../../core/voice-sound");

// What only the phone itself can do: play a voice note and save a file. The browser build uses chat-device.web.js.
const FOLDER_KEY = "whatsapp.saveFolder";
const PICTURES = "content://com.android.externalstorage.documents/document/primary%3APictures";
const LOAD_CHECKS = 80;
const isIphone = Platform.OS === "ios";
const wait = (ms) => new Promise((resolve) => { setTimeout(resolve, ms); });
let isCleaned = false;
let soundCount = 0;

// Customers' files stay in the app's own temporary folder only while they are used.
function temporaryFolder() {
  const folder = new Directory(Paths.cache, "whatsapp");
  if (!isCleaned && folder.exists) folder.delete();
  isCleaned = true;
  folder.create({ idempotent: true });
  return folder;
}

function discard(file) {
  if (file.exists) file.delete();
}

function fetchFile(source, fileName) {
  return File.downloadFileAsync(source.uri, new File(temporaryFolder(), fileName), { headers: source.headers, idempotent: true });
}

async function fetchSound(source) {
  soundCount += 1;
  const file = await fetchFile(source, `voice-${soundCount}`);
  if (!isIphone) return file;

  try {
    const bytes = await file.bytes();
    const ending = soundEnding(bytes);
    const sound = new File(file.parentDirectory, `${file.name}.${ending === "ogg" ? "caf" : ending}`);
    sound.write(ending === "ogg" ? oggToCaf(bytes) : bytes);
    return sound;
  } finally {
    discard(file);
  }
}

// onStatus gets { isPlaying, position, length } in seconds; onEnd is called when the sound is over.
async function openSound(source, { from, speed, onStatus, onEnd }) {
  const file = await fetchSound(source);
  const player = createAudioPlayer(file.uri, { updateInterval: 200 });
  let follow = null;
  const close = () => {
    if (follow) follow.remove();
    player.pause();
    player.remove();
    player.release();
    discard(file);
  };

  try {
    await setAudioModeAsync({ playsInSilentMode: true, interruptionMode: "doNotMix" });
    for (let checks = 0; !player.isLoaded; checks += 1) {
      if (checks === LOAD_CHECKS) throw new Error("The voice note did not load.");
      await wait(100);
    }

    player.setPlaybackRate(speed);
    if (from > 0) await player.seekTo(from, 0, 0);
    player.play();
    follow = player.addListener("playbackStatusUpdate", (status) => {
      if (status.didJustFinish) onEnd();
      else onStatus({ isPlaying: status.playing, position: status.currentTime, length: Number.isFinite(status.duration) ? status.duration : 0 });
    });
  } catch (error) {
    close();
    throw error;
  }

  return {
    play: () => player.play(),
    pause: () => player.pause(),
    seek: (seconds) => player.seekTo(seconds, 0, 0).catch(() => {}),
    setSpeed: (value) => player.setPlaybackRate(value),
    close
  };
}

// Android: the person picks a folder the first time, and the app may keep saving there.
async function saveFolder() {
  const known = await AsyncStorage.getItem(FOLDER_KEY);
  if (known) {
    const folder = new Directory(known);
    if (folder.exists) return folder;
  }

  try {
    const folder = await Directory.pickDirectoryAsync(PICTURES);
    await AsyncStorage.setItem(FOLDER_KEY, folder.uri);
    return folder;
  } catch (error) {
    if (/cancel/i.test(`${error.code} ${error.message}`)) return null;
    throw error;
  }
}

// True when the file is saved and the phone itself has not said so.
async function saveFile(source, fileName) {
  const folder = isIphone ? null : await saveFolder();
  if (!isIphone && !folder) return false;

  const file = await fetchFile(source, fileName);
  try {
    if (isIphone) {
      await Sharing.shareAsync(file.uri);
      return false;
    }

    const bytes = await file.bytes();
    try {
      folder.createFile(fileName, file.type || "application/octet-stream").write(bytes);
    } catch (error) {
      // The folder may be gone or closed to the app, so the next save asks for one again.
      await AsyncStorage.removeItem(FOLDER_KEY);
      throw error;
    }

    return true;
  } finally {
    discard(file);
  }
}

module.exports = { openSound, saveFile };
