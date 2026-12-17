using System;
using System.Runtime.InteropServices;

namespace SpareParts.Desktop.Wpf.Media.MediaFoundation
{
    [ComImport]
    [Guid("045fa593-8799-42b8-bc8d-8968c6453507")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMfMediaBuffer
    {
        void Lock(out IntPtr memory, out int capacity, out int length);

        void Unlock();

        void GetCurrentLength(out int length);

        void SetCurrentLength(int length);
    }
}
