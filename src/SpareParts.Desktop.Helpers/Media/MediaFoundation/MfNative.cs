using System;
using System.Runtime.InteropServices;

namespace SpareParts.Desktop.Wpf.Media.MediaFoundation
{
    /// <summary>The few Windows Media Foundation calls needed to decode a voice note.</summary>
    internal static class MfNative
    {
        public const int Version = 0x00020070;
        public const int StartupLite = 1;
        public const int MessageDrain = 1;
        public const int NeedMoreInput = unchecked((int)0xC00D6D72);

        public static readonly Guid OpusDecoder = new("63e17c10-2d43-4c42-8fe3-8d8b63e46a6a");
        public static readonly Guid MajorType = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        public static readonly Guid SubType = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        public static readonly Guid SampleRate = new("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
        public static readonly Guid ChannelCount = new("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        public static readonly Guid Audio = new("73647561-0000-0010-8000-00aa00389b71");
        public static readonly Guid Opus = new("0000704f-0000-0010-8000-00aa00389b71");
        public static readonly Guid FloatSound = new("00000003-0000-0010-8000-00aa00389b71");

        [DllImport("mfplat.dll")]
        public static extern int MFStartup(int version, int flags);

        [DllImport("mfplat.dll")]
        public static extern int MFShutdown();

        [DllImport("mfplat.dll")]
        public static extern int MFCreateMediaType(out IMfMediaType mediaType);

        [DllImport("mfplat.dll")]
        public static extern int MFCreateSample(out IMfSample sample);

        [DllImport("mfplat.dll")]
        public static extern int MFCreateMemoryBuffer(int size, out IMfMediaBuffer buffer);
    }
}
