namespace StarChartDemo.Models;

/// <summary>Display row describing one star from the current navigation point.</summary>
public sealed class NearbyStarEntry
{
    public Star Star { get; }
    public string DisplayName => Star.DisplayName;
    public string Details { get; }

    public NearbyStarEntry(Star star, double distanceLightYears, double bearingDegrees, double pathDegrees)
    {
        Star = star;
        Details = $"{distanceLightYears:N2} ly  ·  Bearing {bearingDegrees:N0}°  ·  Path {pathDegrees:+0;-0;0}°";
    }
}
