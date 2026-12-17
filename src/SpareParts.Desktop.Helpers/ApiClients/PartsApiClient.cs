using SpareParts.Desktop.Wpf.Interfaces;
using SpareParts.Domain.Inventory;
using SpareParts.Domain.Scanning;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using RestSharp;

namespace SpareParts.Desktop.Wpf
{
    public sealed class PartsApiClient : FeatureApiClientBase, IPartsApiClient
    {
        public PartsApiClient(IRestClientFactory restClientFactory, IApiTokenProvider tokenProvider)
            : base(restClientFactory, tokenProvider, AppSettings.InventoryApiBaseUrl)
        {
        }

        public Task<List<PartDto>> GetPartsAsync() => RetrieveAllPagesAsync<PartDto>("api/parts");

        public Task<PartSearchResultDto> SearchPartsAsync(PartSearchRequest request)
            => RetrieveOneAsync<PartSearchResultDto>($"api/parts/search?{ToSearchQuery(request)}", "Part search was empty.");

        public Task<PartsSummaryDto> GetPartsSummaryAsync()
            => RetrieveOneAsync<PartsSummaryDto>("api/parts/summary", "Parts summary was empty.");

        public Task<PartsByCarDto> GetPartsByCarAsync()
            => RetrieveOneAsync<PartsByCarDto>("api/parts/by-car", "Parts by car were empty.");

        public Task<List<PartDto>> GetRelatedPartsAsync(int partId)
            => RetrieveAsync<PartDto>($"api/parts/{partId}/related?similar=true");

        public Task SetPartPriceAsync(int partId, decimal salePrice)
            => EditAsync($"api/parts/{partId}/price", new SetPartPriceRequest { SalePrice = salePrice });

        public Task<DeadStockReportDto> GetDeadStockAsync(int minDormantDays = 90, int take = 25)
            => RetrieveOneAsync<DeadStockReportDto>($"api/parts/dead-stock?minDormantDays={minDormantDays}&take={take}", "Dead stock report was empty.");

        public Task<PartListingPackageDto> GetListingPackageAsync(int partId)
            => RetrieveOneAsync<PartListingPackageDto>($"api/parts/{partId}/listing-package", "Listing package was empty.");

        public Task<List<ScanLookupResultDto>> ResolveScanAsync(string code)
            => RetrieveAsync<ScanLookupResultDto>($"api/scans/resolve?code={Uri.EscapeDataString(code ?? string.Empty)}");

        public async Task<VisualPartSearchResponseDto> SearchPartsByImageAsync(string imagePath, string? hint = null, int limit = 10)
        {
            if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            {
                throw new FileNotFoundException("Choose an image file before searching.", imagePath);
            }

            var request = CreateRequest("api/scans/visual-search", Method.Post);
            request.AlwaysMultipartFormData = true;
            request.AddFile("image", imagePath);
            request.AddParameter("hint", hint ?? string.Empty);
            request.AddParameter("limit", limit);

            var response = await Client.ExecuteAsync<VisualPartSearchResponseDto>(request);
            ApiClientBase.EnsureSuccess(response, "POST api/scans/visual-search failed.");
            return response.Data ?? new VisualPartSearchResponseDto { Message = "Picture search returned no response." };
        }

        public Task<List<PartStockDto>> GetPartStockAsync(int partId)
            => RetrieveAsync<PartStockDto>($"api/parts/{partId}/stock");

        public Task TransferPartAsync(int partId, TransferPartRequest request)
            => AddAsync($"api/parts/{partId}/transfer", request);

        public Task UpdateUsedCarAsync(int partId, UpdatePartUsedCarRequest request)
            => EditAsync($"api/parts/{partId}/usedcar", request);

        public Task<GeneratePartNotesResponse> GeneratePartNotesAsync(GeneratePartNotesRequest request)
            => AddAsync<GeneratePartNotesResponse>("api/parts/ai/notes", request, "AI did not return part notes.");

        private static string ToSearchQuery(PartSearchRequest request)
        {
            var pairs = new List<string>();

            void Add(string name, object? value)
            {
                var text = Convert.ToString(value, CultureInfo.InvariantCulture);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    pairs.Add($"{name}={Uri.EscapeDataString(text)}");
                }
            }

            Add("q", request.Q?.Trim());
            Add("wide", request.Wide ? "true" : null);
            Add("partId", request.PartId);
            foreach (var id in request.Ids ?? [])
            {
                Add("ids", id);
            }

            Add("usedCarId", request.UsedCarId);
            Add("unassigned", request.Unassigned ? "true" : null);
            Add("warehouseId", request.WarehouseId);
            Add("brand", request.Brand);
            Add("location", request.Location);
            Add("categoryId", request.CategoryId);
            Add("condition", request.Condition);
            Add("inStock", request.InStock ? "true" : null);
            Add("withPrice", request.WithPrice ? "true" : null);
            Add("minPrice", request.MinPrice);
            Add("maxPrice", request.MaxPrice);
            Add("status", request.Status);
            Add("sort", request.Sort);
            Add("withDemand", request.WithDemand ? "true" : null);
            Add("page", request.Page);
            Add("pageSize", request.PageSize);
            return string.Join("&", pairs);
        }
    }
}
