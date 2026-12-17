namespace SpareParts.Domain.Cars;

public static class UsedCarTwinZoneResolver
{
    public static string Resolve(string? name, string? categoryName)
    {
        var value = $"{name} {categoryName}".ToLowerInvariant();
        var left = value.Contains("left") || value.Contains(" lh") || value.Contains("driver");
        var right = value.Contains("right") || value.Contains(" rh") || value.Contains("passenger");

        if (ContainsAny(value, "engine", "motor", "cylinder head", "turbo")) return "engine";
        if (ContainsAny(value, "transmission", "gearbox", "transfer case")) return "transmission";
        if (ContainsAny(value, "headlight", "headlamp", "xenon")) return left ? "headlight-left" : right ? "headlight-right" : "headlight-left";
        if (ContainsAny(value, "tail light", "taillight", "rear lamp")) return left ? "taillight-left" : right ? "taillight-right" : "taillight-left";
        if (ContainsAny(value, "hood", "bonnet")) return "hood";
        if (ContainsAny(value, "trunk", "boot lid", "tailgate")) return "trunk";
        if (HasTerm(value, "front bumper")) return "bumper-front";
        if (HasTerm(value, "rear bumper")) return "bumper-rear";
        if (ContainsAny(value, "fender", "wing")) return left ? "fender-left" : right ? "fender-right" : "fender-left";
        if (HasTerm(value, "door")) return left ? "door-left" : right ? "door-right" : "door-left";
        if (ContainsAny(value, "seat", "interior")) return left ? "seat-left" : right ? "seat-right" : "interior";
        if (ContainsAny(value, "brake", "caliper", "rotor", "hub", "knuckle")) return left ? "wheel-front-left" : right ? "wheel-front-right" : "wheel-front-left";
        if (ContainsAny(value, "wheel", "rim", "tire", "tyre")) return left ? "wheel-rear-left" : right ? "wheel-rear-right" : "wheel-rear-left";
        if (ContainsAny(value, "steering", "rack", "suspension", "control arm", "shock", "strut")) return "front-axle";
        if (ContainsAny(value, "exhaust", "catalytic", "muffler")) return "exhaust";
        if (ContainsAny(value, "radiator", "condenser", "cooling fan")) return "cooling";
        return "other";
    }

    private static bool ContainsAny(string value, params string[] candidates)
        => candidates.Any(candidate => HasTerm(value, candidate));

    private static bool HasTerm(string value, string candidate)
    {
        var start = 0;
        while ((start = value.IndexOf(candidate, start, StringComparison.Ordinal)) >= 0)
        {
            var beforeIsBoundary = start == 0 || !char.IsLetterOrDigit(value[start - 1]);
            var end = start + candidate.Length;
            var afterIsBoundary = end == value.Length || !char.IsLetterOrDigit(value[end]);
            if (beforeIsBoundary && afterIsBoundary) return true;
            start++;
        }

        return false;
    }
}
