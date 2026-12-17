const ImagePicker = require("expo-image-picker");

const MAX_PHOTOS = 10;
const MAX_BYTES = 5 * 1024 * 1024;

// WhatsApp takes JPEG and PNG up to 5 MB. A quality of 0.6 keeps a normal phone photo far below that.
const OPTIONS = { mediaTypes: ["images"], base64: true, exif: false, quality: 0.6 };

// The first letters of the content say what the file really is.
function typeOf(base64) {
  if (base64.startsWith("/9j/")) return { mimeType: "image/jpeg", extension: "jpg" };
  if (base64.startsWith("iVBOR")) return { mimeType: "image/png", extension: "png" };
  return null;
}

async function pickPhotos({ fromCamera, room, t }) {
  if (room <= 0) throw new Error(t("whatsapp.tooManyPhotos", "You can send {count} photos at a time.", { count: MAX_PHOTOS }));
  if (fromCamera) {
    const permission = await ImagePicker.requestCameraPermissionsAsync();
    if (!permission.granted) throw new Error(t("whatsapp.cameraBlocked", "Allow the camera for this app in your phone settings."));
  }

  const result = fromCamera
    ? await ImagePicker.launchCameraAsync(OPTIONS)
    : await ImagePicker.launchImageLibraryAsync({ ...OPTIONS, allowsMultipleSelection: true, selectionLimit: room });
  if (result.canceled) return { photos: [], problem: "" };

  const photos = [];
  let problem = "";
  for (const asset of (result.assets || []).slice(0, room)) {
    const content = String(asset.base64 || "").replace(/^data:[^,]*,/, "");
    const type = typeOf(content);
    if (!type) {
      problem = t("whatsapp.photoType", "WhatsApp only takes JPEG and PNG photos.");
    } else if (content.length * 3 / 4 > MAX_BYTES) {
      problem = t("whatsapp.photoTooBig", "This photo is too big. WhatsApp takes up to 5 MB.");
    } else {
      photos.push({
        key: `${Date.now()}-${photos.length}`,
        uri: asset.uri,
        fileName: `${String(asset.fileName || "photo").replace(/\.[^.]*$/, "")}.${type.extension}`,
        mimeType: type.mimeType,
        base64Content: content
      });
    }
  }

  return { photos, problem };
}

module.exports = { MAX_PHOTOS, pickPhotos };
