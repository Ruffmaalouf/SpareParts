using SpareParts.Desktop.Wpf.Media;
using System.Text;
using Xunit;

namespace SpareParts.ManagementTests.WhatsApp;

public sealed class VoiceNoteDecoderTests
{
    private const int SamplesPerSecond = 48000;
    private const int PreSkip = 312;

    // A 20 ms packet of silence, as Opus writes it.
    private static readonly byte[] Silence = [0xF8, 0xFF, 0xFE];

    [Fact]
    public void Voice_note_becomes_a_wav_file_of_the_same_length()
    {
        var wave = VoiceNoteDecoder.ToWave(VoiceNote(packets: 50));

        Assert.NotNull(wave);
        Assert.Equal("RIFF", Encoding.ASCII.GetString(wave, 0, 4));
        Assert.Equal(1, BitConverter.ToInt16(wave, 22));
        Assert.Equal(SamplesPerSecond, BitConverter.ToInt32(wave, 24));
        var seconds = BitConverter.ToInt32(wave, 40) / 2d / SamplesPerSecond;
        Assert.InRange(seconds, 0.95, 1.0);
    }

    [Fact]
    public void Packets_longer_than_a_segment_are_put_back_together()
    {
        var packet = Enumerable.Range(0, 600).Select(value => (byte)value).ToArray();

        var voice = OggOpusFile.Read([.. Page(Head()), .. Page(Tags()), .. Page(packet)]);

        Assert.NotNull(voice);
        Assert.Equal((1, PreSkip), (voice.Channels, voice.PreSkip));
        Assert.Equal(packet, Assert.Single(voice.Packets));
    }

    [Fact]
    public void Other_files_are_not_taken_for_a_voice_note()
    {
        Assert.Null(VoiceNoteDecoder.ToWave([]));
        Assert.Null(VoiceNoteDecoder.ToWave("not a voice note"u8.ToArray()));
        Assert.Null(VoiceNoteDecoder.ToWave(Page(Head())));
    }

    private static byte[] VoiceNote(int packets)
        => [.. Page(Head()), .. Page(Tags()), .. Enumerable.Repeat(Page(Silence), packets).SelectMany(page => page)];

    private static byte[] Head() => [.. "OpusHead"u8, 1, 1, .. BitConverter.GetBytes((short)PreSkip), .. BitConverter.GetBytes(SamplesPerSecond), 0, 0, 0];

    private static byte[] Tags() => [.. "OpusTags"u8, .. new byte[8]];

    private static byte[] Page(byte[] packet)
    {
        var sizes = Enumerable.Repeat(byte.MaxValue, packet.Length / byte.MaxValue).Append((byte)(packet.Length % byte.MaxValue)).ToArray();
        return [.. "OggS"u8, .. new byte[22], (byte)sizes.Length, .. sizes, .. packet];
    }
}
