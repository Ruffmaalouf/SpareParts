using System.Windows.Media;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>One line icon on a 24 x 24 grid: the lines, and the few spots that are filled in.</summary>
    public sealed class M3IconDrawing
    {
        public M3IconDrawing(string lines, string? spots = null)
        {
            Lines = Parse(lines);
            Spots = spots == null ? null : Parse(spots);
        }

        public Geometry Lines { get; }

        public Geometry? Spots { get; }

        private static Geometry Parse(string path)
        {
            var geometry = Geometry.Parse(path);
            geometry.Freeze();
            return geometry;
        }
    }
}
