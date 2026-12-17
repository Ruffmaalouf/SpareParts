using SpareParts.Desktop.Wpf.Interfaces;
using SpareParts.Domain.Sales;

namespace SpareParts.ManagementTests;

internal sealed class StubSalesApiClient : ISalesApiClient
{
    public Task<CreateSaleResponse> CreateSaleAsync(CreateSaleRequest req) => Task.FromResult(new CreateSaleResponse());

    public Task<List<SalesInvoiceLookupDto>> SearchInvoicesAsync(string query) => Task.FromResult(new List<SalesInvoiceLookupDto>());

    public Task<SalesInvoiceDetailsDto?> GetInvoiceByIdAsync(int invoiceId) => Task.FromResult<SalesInvoiceDetailsDto?>(null);

    public Task UpdateSaleAsync(int invoiceId, UpdateSaleRequest req) => Task.CompletedTask;

    public Task<IssueSalePaymentResponse> IssuePaymentAsync(int invoiceId, IssueSalePaymentRequest req)
        => Task.FromResult(new IssueSalePaymentResponse());
}
