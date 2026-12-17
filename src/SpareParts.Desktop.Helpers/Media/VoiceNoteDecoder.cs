using SpareParts.Desktop.Wpf.Media.MediaFoundation;
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace SpareParts.Desktop.Wpf.Media
{
    /// <summary>
    /// Turns a WhatsApp voice note into a plain WAV file. WPF cannot play Ogg Opus, but Windows 10 and 11
    /// carry an Opus decoder, so nothing has to be installed.
    /// </summary>
    public static class VoiceNoteDecoder
    {
        private const int SamplesPerSecond = 48000;
        private const int BytesPerSample = 2;
        private const int WaveHeaderSize = 44;

        /// <summary>Null when the file is not a WhatsApp voice note.</summary>
        public static byte[]? ToWave(byte[] file)
        {
            var voice = OggOpusFile.Read(file);
            if (voice == null)
            {
                return null;
            }

            using var sound = new MemoryStream();
            sound.SetLength(WaveHeaderSize);
            sound.Position = WaveHeaderSize;
            Decode(voice, sound);
            WriteWaveHeader(sound, voice.Channels);
            return sound.ToArray();
        }

        private static void Decode(OggOpusFile voice, Stream sound)
        {
            Check(MfNative.MFStartup(MfNative.Version, MfNative.StartupLite));
            object? decoder = null;
            IMfSample? output = null;
            IMfMediaBuffer? outputBuffer = null;
            try
            {
                var decoderType = Type.GetTypeFromCLSID(MfNative.OpusDecoder, throwOnError: true)!;
                decoder = Activator.CreateInstance(decoderType)!;
                var transform = (IMfTransform)decoder;
                SetFormats(transform, voice.Channels);
                transform.GetOutputStreamInfo(0, out var info);
                Check(MfNative.MFCreateSample(out output));
                Check(MfNative.MFCreateMemoryBuffer(info.Size, out outputBuffer));
                output.AddBuffer(outputBuffer);

                var skip = voice.PreSkip * voice.Channels;
                foreach (var packet in voice.Packets)
                {
                    if (packet.Length == 0)
                    {
                        continue;
                    }

                    Feed(transform, packet);
                    Drain(transform, output, outputBuffer, sound, ref skip);
                }

                Check(transform.ProcessMessage(MfNative.MessageDrain, IntPtr.Zero));
                Drain(transform, output, outputBuffer, sound, ref skip);
            }
            finally
            {
                Release(outputBuffer);
                Release(output);
                Release(decoder);
                MfNative.MFShutdown();
            }
        }

        private static void SetFormats(IMfTransform transform, int channels)
        {
            Check(MfNative.MFCreateMediaType(out var input));
            IMfMediaType? output = null;
            try
            {
                input.SetGUID(MfNative.MajorType, MfNative.Audio);
                input.SetGUID(MfNative.SubType, MfNative.Opus);
                input.SetUINT32(MfNative.SampleRate, SamplesPerSecond);
                input.SetUINT32(MfNative.ChannelCount, channels);
                Check(transform.SetInputType(0, input, 0));
                Check(transform.GetOutputAvailableType(0, 0, out output));
                output.GetGUID(MfNative.SubType, out var format);
                if (format != MfNative.FloatSound)
                {
                    throw new NotSupportedException("This Windows version decodes voice notes in an unknown way.");
                }

                Check(transform.SetOutputType(0, output, 0));
            }
            finally
            {
                Release(output);
                Release(input);
            }
        }

        private static void Feed(IMfTransform transform, byte[] packet)
        {
            Check(MfNative.MFCreateSample(out var sample));
            IMfMediaBuffer? buffer = null;
            try
            {
                Check(MfNative.MFCreateMemoryBuffer(packet.Length, out buffer));
                buffer.Lock(out var memory, out _, out _);
                Marshal.Copy(packet, 0, memory, packet.Length);
                buffer.Unlock();
                buffer.SetCurrentLength(packet.Length);
                sample.AddBuffer(buffer);
                Check(transform.ProcessInput(0, sample, 0));
            }
            finally
            {
                Release(buffer);
                Release(sample);
            }
        }

        private static void Drain(IMfTransform transform, IMfSample sample, IMfMediaBuffer buffer, Stream sound, ref int skip)
        {
            while (true)
            {
                buffer.SetCurrentLength(0);
                var output = new MfOutputBuffer { Sample = sample };
                var result = transform.ProcessOutput(0, 1, ref output, out _);
                if (result == MfNative.NeedMoreInput)
                {
                    return;
                }

                Check(result);
                buffer.Lock(out var memory, out _, out var length);
                var samples = new float[length / sizeof(float)];
                Marshal.Copy(memory, samples, 0, samples.Length);
                buffer.Unlock();

                var start = Math.Min(skip, samples.Length);
                skip -= start;
                Write(sound, samples.AsSpan(start));
            }
        }

        private static void Write(Stream sound, ReadOnlySpan<float> samples)
        {
            var bytes = new byte[samples.Length * BytesPerSample];
            var words = MemoryMarshal.Cast<byte, short>(bytes.AsSpan());
            for (var index = 0; index < samples.Length; index++)
            {
                words[index] = (short)(Math.Clamp(samples[index], -1f, 1f) * short.MaxValue);
            }

            sound.Write(bytes);
        }

        private static void WriteWaveHeader(Stream sound, int channels)
        {
            var soundSize = (int)(sound.Length - WaveHeaderSize);
            sound.Position = 0;
            using var writer = new BinaryWriter(sound, System.Text.Encoding.ASCII, leaveOpen: true);
            writer.Write("RIFF"u8);
            writer.Write(WaveHeaderSize - 8 + soundSize);
            writer.Write("WAVEfmt "u8);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)channels);
            writer.Write(SamplesPerSecond);
            writer.Write(SamplesPerSecond * channels * BytesPerSample);
            writer.Write((short)(channels * BytesPerSample));
            writer.Write((short)(BytesPerSample * 8));
            writer.Write("data"u8);
            writer.Write(soundSize);
        }

        private static void Check(int result) => Marshal.ThrowExceptionForHR(result);

        private static void Release(object? item)
        {
            if (item != null)
            {
                Marshal.ReleaseComObject(item);
            }
        }
    }
}
