using Microsoft.Extensions.DependencyInjection;

namespace SpareParts.ArchitectureTests.TestDoubles;

/// <summary>Counts how often a background agent tries to open a scope, i.e. to start real work.</summary>
internal sealed class CountingServiceScopeFactory : IServiceScopeFactory
{
    public int CreateScopeCalls { get; private set; }

    public IServiceScope CreateScope()
    {
        CreateScopeCalls++;
        return new ServiceCollection().BuildServiceProvider().CreateScope();
    }
}
