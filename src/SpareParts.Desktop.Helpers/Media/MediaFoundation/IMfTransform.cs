using System;
using System.Runtime.InteropServices;

namespace SpareParts.Desktop.Wpf.Media.MediaFoundation
{
    /// <summary>
    /// Windows finds these methods by their place in the list, so the ones the app never calls
    /// must stay here to keep the order.
    /// </summary>
    [ComImport]
    [Guid("bf94c121-5b05-4e6f-8000-ba598961414d")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMfTransform
    {
        void Unused1();

        void Unused2();

        void Unused3();

        void Unused4();

        void GetOutputStreamInfo(int stream, out MfOutputInfo info);

        void Unused6();

        void Unused7();

        void Unused8();

        void Unused9();

        void Unused10();

        void Unused11();

        [PreserveSig]
        int GetOutputAvailableType(int stream, int index, out IMfMediaType mediaType);

        [PreserveSig]
        int SetInputType(int stream, IMfMediaType mediaType, int flags);

        [PreserveSig]
        int SetOutputType(int stream, IMfMediaType mediaType, int flags);

        void Unused15();

        void Unused16();

        void Unused17();

        void Unused18();

        void Unused19();

        void Unused20();

        [PreserveSig]
        int ProcessMessage(int message, IntPtr parameter);

        [PreserveSig]
        int ProcessInput(int stream, IMfSample sample, int flags);

        [PreserveSig]
        int ProcessOutput(int flags, int count, ref MfOutputBuffer output, out int status);
    }
}
