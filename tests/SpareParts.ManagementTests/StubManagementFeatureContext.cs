using System.Windows.Input;
using SpareParts.Desktop.Wpf.Interfaces;
using SpareParts.Desktop.Wpf.Management;

namespace SpareParts.ManagementTests;

/// <summary>A context whose coordinator talks to stub API clients, for view models that search parts.</summary>
internal sealed class StubManagementFeatureContext(IPartsApiClient partsApi) : IManagementFeatureContext
{
    public List<string> Messages { get; } = new();

    public ManagementCoordinator Coordinator { get; } = new(new RecordingCrudApiClient(), new StubCarCatalogApiClient(), partsApi);
    public ICommand? ImportTableCommand => null;
    public Task RefreshAsync() => Task.CompletedTask;
    public void SetStatus(string message, bool success) => Messages.Add(message);
    public string GetDefaultCurrencyCode() => "USD";
}
