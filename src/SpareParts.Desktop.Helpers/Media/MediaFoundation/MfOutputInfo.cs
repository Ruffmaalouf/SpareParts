using System.Runtime.InteropServices;

namespace SpareParts.Desktop.Wpf.Media.MediaFoundation
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct MfOutputInfo
    {
        public int Flags;
        public int Size;
        public int Alignment;
    }
}
