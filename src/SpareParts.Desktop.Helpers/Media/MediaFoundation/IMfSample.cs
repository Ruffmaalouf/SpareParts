using System.Runtime.InteropServices;

namespace SpareParts.Desktop.Wpf.Media.MediaFoundation
{
    /// <summary>
    /// Windows finds these methods by their place in the list, so the ones the app never calls
    /// must stay here to keep the order.
    /// </summary>
    [ComImport]
    [Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMfSample
    {
        void Unused1();

        void Unused2();

        void Unused3();

        void Unused4();

        void Unused5();

        void Unused6();

        void Unused7();

        void Unused8();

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

        void Unused19();

        void Unused20();

        void Unused21();

        void Unused22();

        void Unused23();

        void Unused24();

        void Unused25();

        void Unused26();

        void Unused27();

        void Unused28();

        void Unused29();

        void Unused30();

        void Unused31();

        void Unused32();

        void Unused33();

        void Unused34();

        void Unused35();

        void Unused36();

        void Unused37();

        void Unused38();

        void Unused39();

        void AddBuffer(IMfMediaBuffer buffer);
    }
}
