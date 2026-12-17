using System;
using System.Collections.Generic;
using System.IO;

namespace SpareParts.Desktop.Wpf.Media
{
    /// <summary>The sound packets of a WhatsApp voice note (Opus audio in an Ogg file), not yet decoded.</summary>
    public sealed class OggOpusFile
    {
        private const int PageHeaderSize = 27;
        private const int HeadSize = 19;

        // The header and the tags come before the sound.
        private const int HeaderPackets = 2;

        private OggOpusFile(int channels, int preSkip, IReadOnlyList<byte[]> packets)
        {
            Channels = channels;
            PreSkip = preSkip;
            Packets = packets;
        }

        public int Channels { get; }

        /// <summary>Samples at the start that only warm up the decoder and are not meant to be heard.</summary>
        public int PreSkip { get; }

        public IReadOnlyList<byte[]> Packets { get; }

        /// <summary>Null when the file is not Ogg Opus or is damaged.</summary>
        public static OggOpusFile? Read(byte[] file)
        {
            var packets = new List<byte[]>();
            using var packet = new MemoryStream();
            var offset = 0;
            while (offset + PageHeaderSize <= file.Length && file.AsSpan(offset, 4).SequenceEqual("OggS"u8))
            {
                int segmentCount = file[offset + 26];
                var segments = offset + PageHeaderSize;
                var data = segments + segmentCount;
                if (data > file.Length)
                {
                    break;
                }

                for (var index = 0; index < segmentCount; index++)
                {
                    int size = file[segments + index];
                    if (data + size > file.Length)
                    {
                        return Create(packets);
                    }

                    packet.Write(file, data, size);
                    data += size;
                    if (size < byte.MaxValue)
                    {
                        packets.Add(packet.ToArray());
                        packet.SetLength(0);
                    }
                }

                offset = data;
            }

            return Create(packets);
        }

        private static OggOpusFile? Create(List<byte[]> packets)
        {
            if (packets.Count <= HeaderPackets
                || packets[0].Length < HeadSize
                || !packets[0].AsSpan(0, 8).SequenceEqual("OpusHead"u8)
                || packets[0][9] is not (1 or 2))
            {
                return null;
            }

            var head = packets[0];
            return new OggOpusFile(head[9], head[10] | (head[11] << 8), packets.GetRange(HeaderPackets, packets.Count - HeaderPackets));
        }
    }
}
