using SpareParts.Desktop.Wpf.Interfaces;
using SpareParts.Domain.Inventory;
using SpareParts.Domain.Scanning;

namespace SpareParts.ManagementTests;

internal sealed class StubPartsApiClient : IPartsApiClient
{
    public GeneratePartNotesRequest? LastRequest { get; private set; }
    public GeneratePartNotesResponse Response { get; set; } = new()
    {
        SuggestedNotes = "Suggested AI notes.",
        SuggestedAveragePrice = 37.5m
    };

    public List<PartSearchRequest> SearchRequests { get; } = new();
    public Func<PartSearchRequest, PartSearchResultDto> Search { get; set; } = _ => new PartSearchResultDto();
    public List<(int PartId, decimal SalePrice)> SavedPrices { get; } = new();

    public Task<List<PartDto>> GetPartsAsync() => Task.FromResult(new List<PartDto>());

    public Task<PartSearchResultDto> SearchPartsAsync(PartSearchRequest request)
    {
        SearchRequests.Add(request);
        return Task.FromResult(Search(request));
    }

    public PartsSummaryDto Summary { get; set; } = new();
    public PartsByCarDto ByCar { get; set; } = new();
    public Func<int, List<PartDto>> Related { get; set; } = _ => new List<PartDto>();

    public Task<PartsSummaryDto> GetPartsSummaryAsync() => Task.FromResult(Summary);

    public Task<PartsByCarDto> GetPartsByCarAsync() => Task.FromResult(ByCar);

    public Task<List<PartDto>> GetRelatedPartsAsync(int partId) => Task.FromResult(Related(partId));

    public Task SetPartPriceAsync(int partId, decimal salePrice)
    {
        SavedPrices.Add((partId, salePrice));
        return Task.CompletedTask;
    }

    public Task<DeadStockReportDto> GetDeadStockAsync(int minDormantDays = 90, int take = 25)
        => Task.FromResult(new DeadStockReportDto
        {
            GeneratedAt = DateTime.UtcNow,
            MinDormantDays = minDormantDays
        });

    public Task<List<ScanLookupResultDto>> ResolveScanAsync(string code)
        => Task.FromResult(new List<ScanLookupResultDto>());

    public Task<VisualPartSearchResponseDto> SearchPartsByImageAsync(string imagePath, string? hint = null, int limit = 10)
        => Task.FromResult(new VisualPartSearchResponseDto());

    public Task<List<PartStockDto>> GetPartStockAsync(int partId)
        => Task.FromResult(new List<PartStockDto>());

    public Task<PartListingPackageDto> GetListingPackageAsync(int partId)
        => Task.FromResult(new PartListingPackageDto { PartId = partId });

    public Task TransferPartAsync(int partId, TransferPartRequest request)
        => Task.CompletedTask;

    public Task UpdateUsedCarAsync(int partId, UpdatePartUsedCarRequest request)
        => Task.CompletedTask;

    public Task<GeneratePartNotesResponse> GeneratePartNotesAsync(GeneratePartNotesRequest request)
    {
        LastRequest = request;
        return Task.FromResult(Response);
    }
}
