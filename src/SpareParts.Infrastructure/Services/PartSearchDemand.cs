namespace SpareParts.Infrastructure.Services;

/// <summary>An open customer request that a part matches.</summary>
internal sealed class PartSearchDemand
{
    public int PartId { get; set; }
    public int RequestId { get; set; }
}
