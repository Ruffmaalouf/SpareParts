namespace SpareParts.Api.Notifications;

/// <summary>
/// Bound from the <c>IntakeTeardownAgent</c> configuration section (environment variable
/// <c>IntakeTeardownAgent__Enabled</c>). Off unless explicitly switched on: on its first run the agent
/// creates draft parts for every received used car still waiting, and the Pricing Agent then prices and
/// activates them without further input.
/// </summary>
public sealed class IntakeTeardownAgentOptions
{
    public const string SectionName = "IntakeTeardownAgent";

    public bool Enabled { get; init; }
}
