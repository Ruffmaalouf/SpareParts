using System.Buffers.Binary;
using SpareParts.Infrastructure.Services;
using Xunit;

namespace SpareParts.ArchitectureTests;

public class VoiceNoteReaderTests
{
    private const int PreSkip = 312;
    private const int SamplesPerPacket = 960;

    [Fact]
    public void Length_and_shape_come_from_the_file()
    {
        // Ten seconds: five quiet ones, then five loud ones.
        var packets = Enumerable.Repeat(8, 250).Concat(Enumerable.Repeat(300, 250));

        var info = VoiceNoteReader.Read(OggOpus(packets));

        Assert.NotNull(info);
        Assert.Equal(10, info.DurationSeconds);
        Assert.Equal(new string('0', VoiceNoteReader.BarCount / 2) + new string('9', VoiceNoteReader.BarCount / 2), info.Waveform);
    }

    [Fact]
    public void A_very_short_note_still_has_a_length_and_every_bar()
    {
        var info = VoiceNoteReader.Read(OggOpus([40, 40, 40]));

        Assert.Equal(1, info!.DurationSeconds);
        Assert.Equal(VoiceNoteReader.BarCount, info.Waveform.Length);
    }

    [Fact]
    public void Other_or_damaged_files_are_left_without_a_shape()
    {
        var whole = OggOpus([50, 60, 70]);

        Assert.Null(VoiceNoteReader.Read([]));
        Assert.Null(VoiceNoteReader.Read("ID3 not an ogg file at all, but long enough"u8));
        for (var length = 0; length < whole.Length; length++)
        {
            // Must never throw, whatever arrives.
            _ = VoiceNoteReader.Read(whole.AsSpan(0, length));
        }
    }

    private static byte[] OggOpus(IEnumerable<int> packetSizes)
    {
        using var file = new MemoryStream();
        var head = new byte[19];
        "OpusHead"u8.CopyTo(head);
        BinaryPrimitives.WriteUInt16LittleEndian(head.AsSpan(10), PreSkip);
        WritePage(file, 0, head);
        WritePage(file, 0, new byte[16]);
        long position = PreSkip;
        foreach (var size in packetSizes)
        {
            position += SamplesPerPacket;
            WritePage(file, position, new byte[size]);
        }

        return file.ToArray();
    }

    private static void WritePage(Stream file, long position, byte[] packet)
    {
        var header = new byte[27];
        "OggS"u8.CopyTo(header);
        BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(6), position);
        var segments = Enumerable.Repeat((byte)255, packet.Length / 255).Append((byte)(packet.Length % 255)).ToArray();
        header[26] = (byte)segments.Length;
        file.Write(header);
        file.Write(segments);
        file.Write(packet);
    }
}
