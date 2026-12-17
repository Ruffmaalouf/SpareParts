using System.Buffers.Binary;

namespace SpareParts.Infrastructure.Services;

/// <summary>
/// Reads the length and the loudness shape of a WhatsApp voice note (Opus audio in an Ogg file)
/// without decoding it. Opus spends more bytes on louder, busier sound, so the size of each packet
/// follows the voice: pauses are small packets, speech is large ones.
/// </summary>
public static class VoiceNoteReader
{
    public const int BarCount = 56;
    private const int PageHeaderSize = 27;
    private const int SamplesPerSecond = 48000;

    /// <summary>Null when the file is not Ogg Opus or is damaged.</summary>
    public static VoiceNoteInfo? Read(ReadOnlySpan<byte> file)
    {
        var packetSizes = new List<int>();
        var packetSize = 0;
        long lastPosition = 0;
        var preSkip = -1;
        var offset = 0;

        while (offset + PageHeaderSize <= file.Length && file.Slice(offset, 4).SequenceEqual("OggS"u8))
        {
            var position = BinaryPrimitives.ReadInt64LittleEndian(file.Slice(offset + 6, 8));
            int segmentCount = file[offset + 26];
            var dataStart = offset + PageHeaderSize + segmentCount;
            if (dataStart > file.Length)
            {
                break;
            }

            var segments = file.Slice(offset + PageHeaderSize, segmentCount);
            if (preSkip < 0)
            {
                var head = file[dataStart..];
                if (head.Length < 12 || !head[..8].SequenceEqual("OpusHead"u8))
                {
                    return null;
                }

                preSkip = BinaryPrimitives.ReadUInt16LittleEndian(head.Slice(10, 2));
            }

            var dataSize = 0;
            foreach (var segment in segments)
            {
                dataSize += segment;
                packetSize += segment;
                if (segment < 255)
                {
                    packetSizes.Add(packetSize);
                    packetSize = 0;
                }
            }

            lastPosition = Math.Max(lastPosition, position);
            offset = dataStart + dataSize;
        }

        // The first two packets are the header and the tags, not sound.
        const int headerPackets = 2;
        var samples = lastPosition - Math.Max(preSkip, 0);
        if (preSkip < 0 || samples <= 0 || packetSizes.Count <= headerPackets)
        {
            return null;
        }

        var seconds = (int)Math.Min(int.MaxValue, Math.Max(1, (samples + (SamplesPerSecond / 2)) / SamplesPerSecond));
        return new VoiceNoteInfo(seconds, Shape(packetSizes.GetRange(headerPackets, packetSizes.Count - headerPackets)));
    }

    private static string Shape(List<int> sizes)
    {
        var bars = new double[BarCount];
        for (var bar = 0; bar < BarCount; bar++)
        {
            var from = bar * sizes.Count / BarCount;
            var to = Math.Max(from + 1, (bar + 1) * sizes.Count / BarCount);
            for (var index = from; index < to; index++)
            {
                bars[bar] += sizes[index];
            }

            bars[bar] /= to - from;
        }

        var low = bars.Min();
        var range = bars.Max() - low;
        return string.Create(BarCount, (bars, low, range), static (text, state) =>
        {
            for (var index = 0; index < text.Length; index++)
            {
                var level = state.range < 1 ? 4 : (int)Math.Round((state.bars[index] - state.low) / state.range * 9);
                text[index] = (char)('0' + level);
            }
        });
    }
}
