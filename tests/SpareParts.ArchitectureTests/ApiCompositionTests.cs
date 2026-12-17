using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SpareParts.Api.Controllers;
using SpareParts.Api.Hosting;
using SpareParts.Api.Notifications;
using SpareParts.Domain.Purchases;
using SpareParts.Domain.Sales;
using SpareParts.Infrastructure.Services;

namespace SpareParts.ArchitectureTests;

public class ApiCompositionTests
{
    public static TheoryData<ServiceCapability[], string[]> CapabilityControllerCases =>
        new()
        {
            { [ServiceCapability.Sales, ServiceCapability.Health], [nameof(SalesController), nameof(SalesReturnsController), nameof(CustomersController), nameof(WebCatalogController), nameof(LoyaltyController), nameof(CustomerPricingController), nameof(WarrantyController), nameof(ShipmentsController), nameof(QuotesController), nameof(NeedBoardController), nameof(SymptomSearchController), nameof(RepairOrdersController), nameof(HalfCutController), nameof(EscrowController), nameof(ListingBoostController), nameof(WhatsAppLinkController), nameof(PartReservationsController), nameof(PriceGeniusController), nameof(CommunityGuardController), nameof(LiveInspectionController), nameof(YardTourController), nameof(NegotiationController), nameof(InstantOfferController), nameof(PartInsuranceController), nameof(HealthController)] },
            { [ServiceCapability.Purchases, ServiceCapability.Health], [nameof(PurchasesController), nameof(SuppliersController), nameof(SupplierPriceHistoryController), nameof(HealthController)] },
            { [ServiceCapability.Inventory, ServiceCapability.Health], [nameof(PartsController), nameof(PartRequestsController), nameof(WarehousesController), nameof(TransactionTypesController), nameof(ScansController), nameof(ReorderController), nameof(PartSubstitutesController), nameof(PartExpiryController), nameof(WatchlistController), nameof(GarageStockController), nameof(ConditionScannerController), nameof(PartPassportController), nameof(QrTagController), nameof(PartGenealogyController), nameof(NewVsUsedController), nameof(HealthController)] },
            { [ServiceCapability.Identity, ServiceCapability.Health], [nameof(AuthController), nameof(UsersController), nameof(RolesController), nameof(TenantsController), nameof(SellerReputationController), nameof(SellerVerificationController), nameof(ReferralController), nameof(MechanicTrustController), nameof(ApiPlatformController), nameof(HealthController)] },
            { [ServiceCapability.Catalog, ServiceCapability.Health], [nameof(BrandsController), nameof(CategoriesController), nameof(CarBrandsController), nameof(CarModelsController), nameof(LocationsController), nameof(UsedCarsController), nameof(CurrenciesController), nameof(AppConstantsController), nameof(ExcelImportController), nameof(VehicleProfileController), nameof(PartReelsController), nameof(CarCrushController), nameof(PartCompatibilityController), nameof(ArPartsFinderController), nameof(HealthController)] },
            { [ServiceCapability.Reporting, ServiceCapability.Health], [nameof(ReportBuilderController), nameof(OwnerCockpitController), nameof(DashboardController), nameof(ClientWorkspaceController), nameof(BusinessAssistantController), nameof(CommunicationsController), nameof(WhatsAppWebhookController), nameof(SearchController), nameof(GrowthController), nameof(ActivityLogController), nameof(MarketPriceController), nameof(VoiceSearchController), nameof(DismantlerForecastController), nameof(RegionalDemandController), nameof(PriceReportController), nameof(KareemController), nameof(HealthController)] },
            { [ServiceCapability.Billing, ServiceCapability.Health], [nameof(PricingController), nameof(SubscriptionController), nameof(PaymentsController), nameof(InvoicesController), nameof(AdminPricingController), nameof(AdminSubscriptionsController), nameof(AdminPaymentsController), nameof(AdminInvoicesController), nameof(HealthController)] }
        };

    [Theory]
    [MemberData(nameof(CapabilityControllerCases))]
    public void AddCapabilityControllers_ShouldExposeOnlyExpectedControllers(ServiceCapability[] capabilities, string[] expectedControllers)
    {
        var actualControllers = GetControllerNames(capabilities);

        Assert.Equal(
            expectedControllers.OrderBy(name => name, StringComparer.Ordinal).ToArray(),
            actualControllers);
    }

    [Fact]
    public void AddCapabilityControllers_WithAllCapabilities_ShouldCoverEveryConcreteApiController()
    {
        var actualControllers = GetControllerNames(Enum.GetValues<ServiceCapability>());
        var expectedControllers = typeof(SalesController).Assembly
            .GetExportedTypes()
            .Where(type =>
                type is { IsClass: true, IsAbstract: false } &&
                type.Name.EndsWith("Controller", StringComparison.Ordinal) &&
                typeof(ControllerBase).IsAssignableFrom(type))
            .Select(type => type.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedControllers, actualControllers);
    }

    [Fact]
    public void AddCapabilities_ShouldRegisterSharedInvoiceServicesOnceWhenSalesAndPurchasesAreEnabled()
    {
        var services = new ServiceCollection();
        services.AddOptions();

        services.AddCapabilities(
            "SpareParts.Api",
            ServiceCapability.Sales,
            ServiceCapability.Purchases,
            ServiceCapability.Sales);

        AssertRegistrationCount<IInvoiceNumberGenerator>(services, 1);
        AssertRegistrationCount<IPaymentStatusPolicy>(services, 1);
        AssertRegistrationCount<IInvoiceTotalsCalculator>(services, 1);
        AssertRegistrationCount<IInventoryService>(services, 1);
        AssertRegistrationCount<IAccountingStrategy<SalesInvoice>>(services, 1);
        AssertRegistrationCount<IAccountingStrategy<PurchaseInvoice>>(services, 1);

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(CustomersService));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(SuppliersService));

        using var provider = services.BuildServiceProvider();
        var profile = provider.GetRequiredService<ServiceProfile>();

        Assert.Equal("SpareParts.Api", profile.ServiceName);
        Assert.Equal(
            [ServiceCapability.Sales, ServiceCapability.Purchases],
            profile.Capabilities);
    }

    [Fact]
    public void AddCapabilities_WhenInventoryEnabled_ShouldRegisterAiBackedPartsServices()
    {
        var services = new ServiceCollection();
        services.AddOptions();
        services.AddSingleton(new OpenAiOptions());

        services.AddCapabilities(
            "SpareParts.Inventory.Api",
            ServiceCapability.Inventory,
            ServiceCapability.Health);

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(PartsService));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(PartNotesAiService));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ScanLookupService));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(VisualPartSearchService));
    }

    [Fact]
    public void AddCapabilities_WhenReportingEnabled_ShouldRegisterCommunicationsServices()
    {
        var services = new ServiceCollection();
        services.AddOptions();

        services.AddCapabilities(
            "SpareParts.Api",
            ServiceCapability.Reporting,
            ServiceCapability.Health);

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(CommunicationsService));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(AccountingService));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(SmartSearchService));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ScanLookupService));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(GrowthIntelligenceService));
        Assert.Contains(
            services,
            descriptor => descriptor.ServiceType == typeof(IHostedService)
                && descriptor.ImplementationType == typeof(ReportBuilderBackgroundRunHostedService));
    }

    private static string[] GetControllerNames(params ServiceCapability[] capabilities)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCapabilityControllers(capabilities);

        using var provider = services.BuildServiceProvider();
        var manager = provider.GetRequiredService<ApplicationPartManager>();

        AddControllerAssemblyParts(manager);

        var feature = new ControllerFeature();
        manager.PopulateFeature(feature);

        return feature.Controllers
            .Select(controller => controller.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }

    private static void AddControllerAssemblyParts(ApplicationPartManager manager)
    {
        var assembly = typeof(SalesController).Assembly;
        var parts = ApplicationPartFactory
            .GetApplicationPartFactory(assembly)
            .GetApplicationParts(assembly);

        foreach (var part in parts.Where(part => manager.ApplicationParts.All(existing => existing.Name != part.Name)))
        {
            manager.ApplicationParts.Add(part);
        }
    }

    private static void AssertRegistrationCount<TService>(IServiceCollection services, int expectedCount)
    {
        Assert.Equal(expectedCount, services.Count(descriptor => descriptor.ServiceType == typeof(TService)));
    }
}
