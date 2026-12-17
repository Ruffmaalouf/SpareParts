using Xunit;

namespace SpareParts.ManagementTests;

/// <summary>
/// Tests that start the one WPF application of the process and shut it down again. They run apart from
/// the others, whose notifications would otherwise be sent to an application that is closing.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class WpfApplicationCollection
{
    public const string Name = "WPF application";
}
