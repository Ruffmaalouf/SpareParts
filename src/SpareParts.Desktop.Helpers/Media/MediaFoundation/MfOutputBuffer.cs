using System;
using System.Runtime.InteropServices;

namespace SpareParts.Desktop.Wpf.Media.MediaFoundation
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct MfOutputBuffer
    {
        public int StreamId;

        [MarshalAs(UnmanagedType.Interface)]
        public IMfSample Sample;

        public int Status;
        public IntPtr Events;
    }
}
