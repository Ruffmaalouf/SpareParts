using SpareParts.Domain.Cars;
using Xunit;

namespace SpareParts.ManagementTests;

public sealed class UsedCarTwinZoneResolverTests
{
    [Theory]
    [InlineData("N54 Engine Block", "Engine", "engine")]
    [InlineData("Bi-Xenon Headlight LH", "Lighting", "headlight-left")]
    [InlineData("Passenger Rear Door", "Body Panels", "door-right")]
    [InlineData("Front brake caliper RH", "Brakes", "wheel-front-right")]
    [InlineData("Catalytic Converter", "Exhaust", "exhaust")]
    [InlineData("Unknown trim clip", "Accessories", "other")]
    public void Resolve_maps_inventory_language_to_selectable_vehicle_zone(string name, string category, string expected)
    {
        Assert.Equal(expected, UsedCarTwinZoneResolver.Resolve(name, category));
    }
}
