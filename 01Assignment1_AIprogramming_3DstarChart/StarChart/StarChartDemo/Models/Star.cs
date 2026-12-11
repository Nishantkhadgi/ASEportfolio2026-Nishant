namespace StarChartDemo.Models;

/// <summary>A star record read from the local HYG CSV catalogue.</summary>
public sealed class Star
{
    public int HygId { get; init; }
    public int? HipId { get; init; }
    public string ProperName { get; init; } = "";
    public string BayerFlamsteed { get; init; } = "";
    public string CatalogueName { get; init; } = "";
    public double RightAscension { get; init; }
    public double Declination { get; init; }
    public double DistanceLightYears { get; init; }
    public double ApparentMagnitude { get; init; }
    public string SpectralClass { get; init; } = "Unknown";
    public double? ColourIndex { get; init; }
    public double X { get; init; }
    public double Y { get; init; }
    public double Z { get; init; }

    public bool HasProperName => !string.IsNullOrWhiteSpace(ProperName);
    public string DisplayName => HasProperName ? ProperName : CatalogueName;
}
