using System;
using System.Runtime.InteropServices;

namespace SpareParts.Desktop.Wpf.Media.MediaFoundation
{
    /// <summary>
    /// Windows finds these methods by their place in the list, so the ones the app never calls
    /// must stay here to keep the order.
    /// </summary>
    [ComImport]
    [Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMfMediaType
    {
        void Unused1();

        void Unused2();

        void Unused3();

        void Unused4();

        void Unused5();

        void Unused6();

        void Unused7();

        void GetGUID([MarshalAs(UnmanagedType.LPStruct)] Guid key, out Guid value);

        void Unused9();

        void Unused10();

        void Unused11();

        void Unused12();

        void Unused13();

        void Unused14();

        void Unused15();

        void Unused16();

        void Unused17();

        void Unused18();

        void SetUINT32([MarshalAs(UnmanagedType.LPStruct)] Guid key, int value);

        void Unused20();

        void Unused21();

        void SetGUID([MarshalAs(UnmanagedType.LPStruct)] Guid key, [MarshalAs(UnmanagedType.LPStruct)] Guid value);
    }
}
