using System;

namespace SpareParts.Desktop.Wpf
{
    /// <summary>One day on the <see cref="TrendChart"/>.</summary>
    public sealed record TrendPoint(DateTime Date, double Value);
}
