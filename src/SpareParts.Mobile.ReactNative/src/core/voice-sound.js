// WhatsApp voice notes are Opus sound in an Ogg file. An iPhone plays Opus only from a CAF file, so the sound
// packets are moved from one file type to the other. The sound itself is not changed.
const RATE = 48000;
const OGG_PAGE = 0x4f676753;
const FRAME_SIZES = { silk: [480, 960, 1920, 2880], hybrid: [480, 960], celt: [120, 240, 480, 960] };

const viewOf = (bytes) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
const textAt = (bytes, start, length) => String.fromCharCode(...bytes.subarray(start, start + length));

// The file ending that fits the sound. An iPhone needs the right one to open the file.
function soundEnding(bytes) {
  if (textAt(bytes, 0, 4) === "OggS") return "ogg";
  if (textAt(bytes, 4, 4) === "ftyp") return "m4a";
  if (textAt(bytes, 0, 5) === "#!AMR") return "amr";
  return bytes[0] === 0xff && (bytes[1] & 0xf6) === 0xf0 ? "aac" : "mp3";
}

function readOgg(bytes) {
  const view = viewOf(bytes);
  const packets = [];
  let open = { size: 0, pieces: [] };
  let end = 0;
  let offset = 0;
  while (offset + 27 <= bytes.length && view.getUint32(offset) === OGG_PAGE) {
    const count = bytes[offset + 26];
    const sizes = bytes.subarray(offset + 27, offset + 27 + count);
    let at = offset + 27 + count;
    if (at + sizes.reduce((sum, size) => sum + size, 0) > bytes.length) break;
    sizes.forEach((size) => {
      open.pieces.push(bytes.subarray(at, at + size));
      open.size += size;
      at += size;
      if (size < 255) {
        packets.push(open);
        open = { size: 0, pieces: [] };
      }
    });
    end = Math.max(end, (view.getInt32(offset + 10, true) * 2 ** 32) + view.getUint32(offset + 6, true));
    offset = at;
  }

  return { packets, end };
}

// The first bytes of an Opus packet say how long its sound is, in samples.
function packetLength({ pieces: [bytes] }) {
  const mode = bytes[0] >> 3;
  const frame = mode < 12 ? FRAME_SIZES.silk[mode & 3] : mode < 16 ? FRAME_SIZES.hybrid[mode & 1] : FRAME_SIZES.celt[mode & 3];
  const code = bytes[0] & 3;
  return frame * (code === 0 ? 1 : code === 3 ? bytes[1] & 63 : 2);
}

function packedNumber(value) {
  const digits = [value & 127];
  for (let rest = value >> 7; rest > 0; rest >>= 7) digits.unshift((rest & 127) | 128);
  return digits;
}

function chunk(name, size, write) {
  const bytes = new Uint8Array(12 + size);
  const view = viewOf(bytes);
  [...name].forEach((letter, index) => { bytes[index] = letter.charCodeAt(0); });
  view.setUint32(8, size);
  write(view, bytes.subarray(12));
  return bytes;
}

function oggToCaf(ogg) {
  const { packets, end } = readOgg(ogg);
  const head = packets.length > 2 && packets[0].pieces[0];
  if (!head || textAt(head, 0, 8) !== "OpusHead" || head[18] !== 0) throw new Error("This is not a voice note.");

  // The first two packets are the header and the tags, not sound.
  const sound = packets.slice(2).filter(({ size }) => size > 0);
  const lengths = sound.map(packetLength);
  const channels = head[9];
  const skip = viewOf(head).getUint16(10, true);
  const total = lengths.reduce((sum, length) => sum + length, 0);
  const played = Math.max(0, Math.min(total, end || total) - skip);
  const sameLength = lengths.every((length) => length === lengths[0]) ? lengths[0] : 0;
  const table = sound.flatMap(({ size }, index) => [...packedNumber(size), ...(sameLength ? [] : packedNumber(lengths[index]))]);

  const parts = [
    Uint8Array.of(0x63, 0x61, 0x66, 0x66, 0, 1, 0, 0),
    chunk("desc", 32, (view, body) => {
      view.setFloat64(12, RATE);
      body.set([0x6f, 0x70, 0x75, 0x73], 8);
      view.setUint32(32, sameLength);
      view.setUint32(36, channels);
    }),
    chunk("chan", 12, (view) => view.setUint32(12, channels === 2 ? 0x650002 : 0x640001)),
    chunk("pakt", 24 + table.length, (view, body) => {
      view.setUint32(16, sound.length);
      view.setUint32(24, played);
      view.setUint32(28, skip);
      view.setUint32(32, Math.max(0, total - skip - played));
      body.set(table, 24);
    }),
    chunk("data", 4 + sound.reduce((sum, { size }) => sum + size, 0), (view, body) => {
      let at = 4;
      sound.forEach(({ pieces }) => pieces.forEach((piece) => {
        body.set(piece, at);
        at += piece.length;
      }));
    })
  ];

  const caf = new Uint8Array(parts.reduce((sum, part) => sum + part.length, 0));
  let at = 0;
  parts.forEach((part) => {
    caf.set(part, at);
    at += part.length;
  });
  return caf;
}

module.exports = { oggToCaf, soundEnding };
