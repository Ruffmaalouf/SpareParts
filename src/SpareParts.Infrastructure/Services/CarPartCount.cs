namespace SpareParts.Infrastructure.Services;

/// <summary>How many active parts are linked to a donor car.</summary>
internal sealed class CarPartCount
{
    public int UsedCarId { get; set; }
    public int PartCount { get; set; }
}
