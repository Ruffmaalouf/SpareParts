// WhatsApp takes JPEG and PNG up to 5 MB. Phone photos are far larger than a chat needs, so they are
// made smaller here; that also turns other picture types into JPEG.
const MAX_SIDE = 2048;
const QUALITY = 0.88;
const KEEP_AS_IS_BYTES = 1200 * 1024;

export async function readChatPhoto(file) {
  const canKeep = file.type === "image/jpeg" && file.size <= KEEP_AS_IS_BYTES;
  const blob = canKeep ? file : await shrink(file);
  return {
    fileName: `${String(file.name || "photo").replace(/\.[^.]*$/, "")}.jpg`,
    mimeType: "image/jpeg",
    base64Content: await toBase64(blob),
    previewUrl: URL.createObjectURL(blob)
  };
}

async function shrink(file) {
  let picture;
  try {
    picture = await createImageBitmap(file);
  } catch {
    throw new Error(`"${file.name || "This file"}" is not a photo this browser can open.`);
  }

  const scale = Math.min(1, MAX_SIDE / Math.max(picture.width, picture.height));
  const canvas = document.createElement("canvas");
  canvas.width = Math.max(1, Math.round(picture.width * scale));
  canvas.height = Math.max(1, Math.round(picture.height * scale));
  const context = canvas.getContext("2d");
  context.fillStyle = "#ffffff";
  context.fillRect(0, 0, canvas.width, canvas.height);
  context.drawImage(picture, 0, 0, canvas.width, canvas.height);
  picture.close();
  const blob = await new Promise((resolve) => canvas.toBlob(resolve, "image/jpeg", QUALITY));
  if (!blob) throw new Error("The photo could not be prepared.");
  return blob;
}

function toBase64(blob) {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result).split(",", 2)[1] || "");
    reader.onerror = () => reject(new Error("The photo could not be read."));
    reader.readAsDataURL(blob);
  });
}
