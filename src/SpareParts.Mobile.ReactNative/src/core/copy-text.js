const { Platform, Share } = require("react-native");

/**
 * Copies at once on the web build and returns true. Phones open the system share sheet, which offers
 * Copy, because this app ships no clipboard module.
 */
async function copyText(text) {
  if (Platform.OS === "web" && globalThis.navigator?.clipboard?.writeText) {
    await globalThis.navigator.clipboard.writeText(text);
    return true;
  }

  await Share.share({ message: text });
  return false;
}

module.exports = { copyText };
