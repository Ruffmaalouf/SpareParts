using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using SpareParts.Api.Notifications;
using SpareParts.ArchitectureTests.TestDoubles;

namespace SpareParts.ArchitectureTests;

public class IntakeTeardownAgentSwitchTests
{
    [Fact]
    public async Task Agent_should_do_nothing_when_the_setting_is_missing()
    {
        var scopeFactory = new CountingServiceScopeFactory();
        using var agent = CreateAgent(scopeFactory, BindOptions(new Dictionary<string, string?>()));

        await agent.StartAsync(CancellationToken.None);
        await agent.ExecuteTask!;

        Assert.Equal(0, scopeFactory.CreateScopeCalls);
    }

    [Fact]
    public async Task Agent_should_run_when_switched_on()
    {
        var scopeFactory = new CountingServiceScopeFactory();
        var options = BindOptions(new Dictionary<string, string?> { ["IntakeTeardownAgent:Enabled"] = "true" });
        using var agent = CreateAgent(scopeFactory, options);

        await agent.StartAsync(CancellationToken.None);
        await agent.StopAsync(CancellationToken.None);

        Assert.Equal(1, scopeFactory.CreateScopeCalls);
    }

    private static IntakeTeardownAgentHostedService CreateAgent(
        CountingServiceScopeFactory scopeFactory,
        IntakeTeardownAgentOptions options)
        => new(scopeFactory, options, NullLogger<IntakeTeardownAgentHostedService>.Instance);

    private static IntakeTeardownAgentOptions BindOptions(Dictionary<string, string?> settings)
        => new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build()
            .GetSection(IntakeTeardownAgentOptions.SectionName)
            .Get<IntakeTeardownAgentOptions>() ?? new IntakeTeardownAgentOptions();
}
