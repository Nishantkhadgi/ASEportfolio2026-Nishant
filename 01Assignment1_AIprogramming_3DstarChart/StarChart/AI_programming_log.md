# AI Programming Log — StarChartDemo

**Course:** Advanced Software Engineering 10542 — AI Programming  
**AI tool:** ChatGPT, used through the web interface. The exact model label was not recorded.  
**Project:** StarChartDemo  
**Updated:** 11 December 2026

## About this record

The first five work items summarize earlier work because the original chats are not all available word for word. They are not verbatim prompts. Code excerpts show the project as it existed at those stages; some differ from the final version. Later items quote actual messages where available.

The “Problems and critique” sections were prepared with ChatGPT by reviewing the project files and star data. They are code-review observations, not test results. The final reorganized project has not been built or tested by ChatGPT.

---

## Work item 1. Project setup and star data

### Request summary

The first work item was to set up the .NET 8 WPF project and add the star data model and CSV loader, including fallback names and useful file/column errors.

### Code and output recorded

These files configure the WPF project, define the star record, and load and validate the CSV. The loader uses header names and creates a display name when the proper name is missing.

#### `StarChartDemo.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <Content Include="data\stars.csv">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </Content>
    <Content Include="DATA-LICENSE.txt">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </Content>
  </ItemGroup>
</Project>
```

#### `Models/Star.cs`

```csharp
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
```

#### `Services/StarCollection.cs`

```csharp
using System.Globalization;
using System.IO;
using StarChartDemo.Models;

namespace StarChartDemo.Services;

/// <summary>Loads, stores, and filters star records from a local CSV file.</summary>
public sealed class StarCollection
{
    public List<Star> Stars { get; } = [];
    public int ProperlyNamedCount => Stars.Count(star => star.HasProperName);
    public int CatalogueNamedCount => Stars.Count - ProperlyNamedCount;

    public static StarCollection LoadFromCsv(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("The star catalogue CSV file was not found.", path);

        using var reader = new StreamReader(path);
        var headerLine = reader.ReadLine();
        if (string.IsNullOrWhiteSpace(headerLine))
            throw new InvalidDataException("The CSV file is empty.");

        var headers = ParseCsvLine(headerLine)
            .Select((name, index) => (name: name.Trim().ToLowerInvariant(), index))
            .ToDictionary(item => item.name, item => item.index);

        string[] required = ["hyg", "ra", "dec", "dist", "mag", "x", "y", "z"];
        var missing = required.Where(name => !headers.ContainsKey(name)).ToArray();
        if (missing.Length > 0)
            throw new InvalidDataException("CSV is missing required columns: " + string.Join(", ", missing));

        var collection = new StarCollection();
        string? line;
        var lineNumber = 1;
        while ((line = reader.ReadLine()) is not null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;

            try
            {
                var values = ParseCsvLine(line);
                string Get(string column) => headers.TryGetValue(column, out var i) && i < values.Count
                    ? values[i].Trim()
                    : "";
                double Number(string column, double fallback = 0) =>
                    double.TryParse(Get(column), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                        ? value : fallback;
                int Integer(string column, int fallback = 0) =>
                    int.TryParse(Get(column), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                        ? value : fallback;

                var hygId = Integer("hyg");
                var hipText = Get("hip");
                int? hipId = int.TryParse(hipText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var hip)
                    ? hip : null;
                var properName = Get("proper");
                var bayerFlamsteed = Get("bf");
                var catalogueName = !string.IsNullOrWhiteSpace(bayerFlamsteed)
                    ? bayerFlamsteed
                    : hipId.HasValue ? $"HIP {hipId.Value}" : $"HYG {hygId}";

                collection.Stars.Add(new Star
                {
                    HygId = hygId,
                    HipId = hipId,
                    ProperName = properName,
                    BayerFlamsteed = bayerFlamsteed,
                    CatalogueName = catalogueName,
                    RightAscension = Number("ra"),
                    Declination = Number("dec"),
                    DistanceLightYears = Number("dist"),
                    ApparentMagnitude = Number("mag", 6),
                    SpectralClass = string.IsNullOrWhiteSpace(Get("spect")) ? "Unknown" : Get("spect"),
                    ColourIndex = double.TryParse(Get("ci"), NumberStyles.Float, CultureInfo.InvariantCulture, out var ci)
                        ? ci : null,
                    X = Number("x"), Y = Number("y"), Z = Number("z")
                });
            }
            catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException)
            {
                // Ignore a malformed data row; the source row and reason remain traceable in the CSV.
            }
        }

        if (collection.Stars.Count == 0)
            throw new InvalidDataException("No valid star rows were found in the CSV file.");
        return collection;
    }

    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        var value = new System.Text.StringBuilder();
        var insideQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var character = line[i];
            if (character == '"')
            {
                if (insideQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    value.Append('"');
                    i++;
                }
                else insideQuotes = !insideQuotes;
            }
            else if (character == ',' && !insideQuotes)
            {
                result.Add(value.ToString());
                value.Clear();
            }
            else value.Append(character);
        }
        result.Add(value.ToString());
        return result;
    }
}
```

### Problems and critique

*Code review based on the project files and `Data/bigstarchart.csv`. The app was not built or run for this review.*

- **Bad rows are not really skipped.** The `catch` only handles `FormatException` and `ArgumentOutOfRangeException`, but every value goes through `TryParse` with a fallback, so neither exception can happen. A damaged row does not get skipped. It becomes a star with x, y, z = 0 (sitting on top of Sol) and magnitude 6, and nothing is counted or reported. `lineNumber` is incremented but never used, and the comment says the bad row "remains traceable", but nothing records it. The current 2,000-row file has no blank x, y or z, so this has not caused a problem yet, but **Load CSV** accepts any file.
- **Hand-written CSV parser.** `ParseCsvLine` handles quoted fields correctly, but it is extra code to maintain and has no tests. A library such as CsvHelper would do this job more safely.
- **Catalogue names are limited.** `CatalogueName` uses only `bf`, then HIP, then the HYG id. The file has `con` filled in for 1,999 of 2,000 stars and it is never used. The `bf` text is also used as it comes, so names show up as `61    Cyg` (extra spaces) or `Alp2Cen`. Only 88 stars have a proper name and 176 have a `bf` value, so most labels are HIP or HYG numbers.
- **Unused fields.** `RightAscension`, `Declination` and `ColourIndex` are loaded but never used. Star colour comes from the spectral class only, and 429 stars have no `ci` value anyway.
- **Spectral class is rough.** 351 of the 2,000 stars (150 of them blank) end up in the "?" group.
- **Units.** Parsecs are converted to light years once, when loading, which keeps the rest of the code simple. But the HYG documentation, the CSV and the app now use different units, and nothing in `Star` says which one a property is in except the name `DistanceLightYears`. `X`, `Y` and `Z` have no unit in their names.
- **The code in this section is an early version.** The excerpts above show the first version (net8.0, a `hyg` column, `data\stars.csv`). The final loader also accepts an `id` column and converts to light years.

---

## Work item 2. Build the WPF interface

### Request summary

The interface work item was to build a dark WPF window with the chart, filtering and search controls, star details, instructions, and a spectral-colour key.

### Code and output recorded

This XAML defines the toolbar, chart canvas, star details panel, keyboard and mouse instructions, spectral colour key, and data note.

#### `MainWindow.xaml`

```xml
<Window x:Class="StarChartDemo.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:controls="clr-namespace:StarChartDemo.Controls"
        Title="3D Star Chart" Height="760" Width="1180" MinHeight="600" MinWidth="850"
        Background="#090D18" Foreground="#F4F6FF" KeyDown="Window_KeyDown">
    <Grid Margin="14">
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto" />
            <RowDefinition Height="*" />
            <RowDefinition Height="Auto" />
        </Grid.RowDefinitions>

        <Border Grid.Row="0" Background="#141B2D" CornerRadius="10" Padding="12" Margin="0,0,0,12">
            <DockPanel LastChildFill="True">
                <StackPanel DockPanel.Dock="Left" Orientation="Horizontal" VerticalAlignment="Center">
                    <Button Content="Load CSV" Click="LoadCsv_Click" Padding="14,7" Margin="0,0,10,0" />
                    <ComboBox x:Name="NameFilter" Width="160" SelectedIndex="0" SelectionChanged="Filter_Changed" Margin="0,0,10,0">
                        <ComboBoxItem Content="All stars" />
                        <ComboBoxItem Content="Proper names" />
                        <ComboBoxItem Content="Catalogue names" />
                    </ComboBox>
                    <TextBox x:Name="SearchBox" Width="190" Height="30" VerticalContentAlignment="Center"
                             ToolTip="Search by star name or catalogue number" TextChanged="Filter_Changed" />
                    <CheckBox x:Name="LabelsCheckBox" Content="Show labels" IsChecked="True"
                              VerticalAlignment="Center" Margin="12,0,10,0" Checked="Filter_Changed" Unchecked="Filter_Changed" />
                    <Button Content="Reset view" Click="ResetView_Click" Padding="14,7" />
                </StackPanel>
                <TextBlock x:Name="CountText" DockPanel.Dock="Right" VerticalAlignment="Center" Margin="16,0,0,0"
                           Foreground="#B7C5E6" Text="Loading star catalogue…" />
            </DockPanel>
        </Border>

        <Border Grid.Row="1" CornerRadius="10" BorderBrush="#28334C" BorderThickness="1" ClipToBounds="True">
            <Grid>
                <Grid x:Name="ChartCanvas" Background="#060914"
                        MouseWheel="ChartCanvas_MouseWheel"
                        PreviewMouseLeftButtonDown="ChartCanvas_PreviewMouseLeftButtonDown"
                        PreviewMouseMove="ChartCanvas_PreviewMouseMove"
                        PreviewMouseLeftButtonUp="ChartCanvas_PreviewMouseLeftButtonUp"
                        MouseRightButtonDown="ChartCanvas_MouseRightButtonDown"
                        MouseRightButtonUp="ChartCanvas_MouseRightButtonUp"
                        MouseMove="ChartCanvas_MouseMove" SizeChanged="ChartCanvas_SizeChanged">
                    <controls:StarfieldRenderer x:Name="Renderer" />
                </Grid>
                <Border HorizontalAlignment="Left" VerticalAlignment="Top" Margin="14" Padding="11"
                        Background="#D9161D31" CornerRadius="8" IsHitTestVisible="False">
                    <StackPanel>
                        <TextBlock Text="3D STAR CHART" FontWeight="Bold" Foreground="#DCE6FF" />
                        <TextBlock Text="Drag: rotate   •   Right-drag: pan   •   Wheel: zoom" Margin="0,5,0,0"
                                   Foreground="#AFC0E4" FontSize="12" />
                        <TextBlock Text="Arrow keys: rotate   •   + / −: zoom" Margin="0,3,0,0"
                                   Foreground="#AFC0E4" FontSize="12" />
                    </StackPanel>
                </Border>
                <Border HorizontalAlignment="Right" VerticalAlignment="Top" Margin="14" Padding="12"
                        Background="#D9161D31" CornerRadius="8" MaxWidth="275" IsHitTestVisible="False">
                    <StackPanel>
                        <TextBlock Text="SELECTED STAR" FontWeight="Bold" Foreground="#DCE6FF" />
                        <TextBlock x:Name="SelectedName" Text="Click a star to see its details" Margin="0,7,0,0"
                                   TextWrapping="Wrap" FontSize="15" FontWeight="SemiBold" />
                        <TextBlock x:Name="SelectedInfo" Margin="0,5,0,0" Foreground="#AFC0E4"
                                   TextWrapping="Wrap" FontSize="12" />
                    </StackPanel>
                </Border>
                <Border HorizontalAlignment="Left" VerticalAlignment="Bottom" Margin="14" Padding="9,7"
                        Background="#D9161D31" CornerRadius="8" IsHitTestVisible="False">
                    <StackPanel Orientation="Horizontal">
                        <TextBlock Text="SPECTRAL: " Foreground="#AFC0E4" FontSize="10" VerticalAlignment="Center" Margin="0,0,5,0" />
                        <TextBlock Text="O  " Foreground="#91BEFF" FontSize="11" />
                        <TextBlock Text="B  " Foreground="#AECFFF" FontSize="11" />
                        <TextBlock Text="A  " Foreground="#E1E9FF" FontSize="11" />
                        <TextBlock Text="F  " Foreground="#FFFAE0" FontSize="11" />
                        <TextBlock Text="G  " Foreground="#FFE1A0" FontSize="11" />
                        <TextBlock Text="K  " Foreground="#FFB175" FontSize="11" />
                        <TextBlock Text="M" Foreground="#FF837B" FontSize="11" />
                    </StackPanel>
                </Border>
            </Grid>
        </Border>

        <TextBlock Grid.Row="2" Margin="3,10,3,0" Foreground="#8795B5" FontSize="11"
                   Text="Data: HYG star catalogue v4.1 (filtered to apparent magnitude ≤ 6). Positions are shown in a perspective projection; the display compresses distance for readability." />
    </Grid>
</Window>
```

### Problems and critique

- **The on-screen data note is wrong for the final data.** `MainWindow.xaml` still says the data is "filtered to apparent magnitude ≤ 6". The final file (`bigstarchart.csv`) is the 2,000 nearest stars (furthest is about 20.5 parsecs). Only 233 of them are magnitude 6 or brighter, and 1,273 are fainter than magnitude 10 (Proxima Centauri is 11.01). The note was true of the earlier 5,070-star file and was never updated.
- **The colour key is incomplete.** It lists O to M, but 351 stars (17.6%) are drawn in the grey "unknown" colour, which is not in the key.
- **Small text and fixed sizes.** Several labels are 10 to 11 px, and the right-hand panel is a fixed 320 px wide. The layout at the 850 px minimum width has not been checked.
- **Colours are chosen by eye.** The spectral colours are plausible but are not taken from a colour-temperature table.

---

## Work item 3. Draw the chart efficiently

### Request summary

The rendering work item was to draw the chart in one WPF render pass, including projected star positions, spectral colours, labels, axes, and selection highlighting.

### Code and output recorded

This renderer performs the projection and draws the background, axes, stars, glows, selection ring, and labels in one render pass.

#### `Controls/StarfieldRenderer.cs`

```csharp
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using StarChartDemo.Models;

namespace StarChartDemo.Controls;

/// <summary>
/// Draws the whole chart in one WPF render pass. It avoids creating thousands of
/// Ellipse and TextBlock controls each time the user rotates or zooms the chart.
/// </summary>
public sealed class StarfieldRenderer : FrameworkElement
{
    private static readonly Brush BackgroundBrush = Freeze(new SolidColorBrush(Color.FromRgb(6, 9, 20)));
    private static readonly Pen AxisPen = FreezePen(new Pen(new SolidColorBrush(Color.FromArgb(55, 95, 125, 171)), 1));
    private static readonly Typeface LabelTypeface = new("Segoe UI");
    private static readonly Dictionary<char, Brush> StarBrushes = new()
    {
        ['O'] = Freeze(new SolidColorBrush(Color.FromRgb(145, 190, 255))),
        ['B'] = Freeze(new SolidColorBrush(Color.FromRgb(174, 207, 255))),
        ['A'] = Freeze(new SolidColorBrush(Color.FromRgb(225, 233, 255))),
        ['F'] = Freeze(new SolidColorBrush(Color.FromRgb(255, 250, 224))),
        ['G'] = Freeze(new SolidColorBrush(Color.FromRgb(255, 225, 160))),
        ['K'] = Freeze(new SolidColorBrush(Color.FromRgb(255, 177, 117))),
        ['M'] = Freeze(new SolidColorBrush(Color.FromRgb(255, 131, 123))),
        ['?'] = Freeze(new SolidColorBrush(Color.FromRgb(204, 210, 225)))
    };
    private static readonly Dictionary<char, Brush> GlowBrushes = BuildGlowBrushes();
    private static readonly Brush SelectedBrush = Freeze(new SolidColorBrush(Colors.White));
    private static readonly Brush LabelBrush = Freeze(new SolidColorBrush(Color.FromRgb(225, 233, 255)));
    private static readonly Brush AxisLabelBrush = Freeze(new SolidColorBrush(Color.FromRgb(95, 125, 171)));

    public IReadOnlyList<Star> Stars { get; set; } = Array.Empty<Star>();
    public IReadOnlyList<Star> LabelCandidates { get; set; } = Array.Empty<Star>();
    public Star? SelectedStar { get; set; }
    public bool ShowLabels { get; set; } = true;
    public double Yaw { get; set; }
    public double Pitch { get; set; }
    public double Zoom { get; set; } = 1;
    public double PanX { get; set; }
    public double PanY { get; set; }
    public double MaxStarRadius { get; set; } = 1;
    public double DistanceLogDenominator { get; set; } = 1;

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var width = ActualWidth;
        var height = ActualHeight;
        if (width < 10 || height < 10) return;

        drawingContext.DrawRectangle(BackgroundBrush, null, new Rect(0, 0, width, height));
        DrawAxes(drawingContext, width, height);

        foreach (var star in Stars)
        {
            var projected = ProjectStar(star);
            if (!projected.HasValue) continue;
            var item = projected.Value;
            if (!IsVisible(item.point, width, height)) continue;

            var baseRadius = Math.Clamp(2.8 - star.ApparentMagnitude * 0.22, 0.9, 3.5);
            var radius = baseRadius * item.depth;
            var spectral = GetSpectralKey(star.SpectralClass);
            if (star.ApparentMagnitude <= 1.5)
                drawingContext.DrawEllipse(GlowBrushes[spectral], null, item.point, radius * 3.4, radius * 3.4);
            drawingContext.DrawEllipse(StarBrushes[spectral], null, item.point, radius, radius);

            if (SelectedStar == star)
                drawingContext.DrawEllipse(null, new Pen(SelectedBrush, 1.4), item.point, radius + 3.5, radius + 3.5);
        }

        if (ShowLabels)
            DrawLabels(drawingContext, width, height);
    }

    public (Point point, double depth)? ProjectStar(Star star)
    {
        var originalRadius = Math.Sqrt(star.X * star.X + star.Y * star.Y + star.Z * star.Z);
        // Log scaling spreads bright nearby stars across the chart while preserving direction.
        var displayedRadius = DistanceLogDenominator > 0 ? Math.Log(1 + originalRadius) / DistanceLogDenominator : 0;
        displayedRadius = Math.Clamp(displayedRadius, 0, 1);
        var radialScale = originalRadius > 0 ? displayedRadius / originalRadius : 0;
        var x = star.X * radialScale;
        var y = star.Y * radialScale;
        var z = star.Z * radialScale;

        var cosYaw = Math.Cos(Yaw); var sinYaw = Math.Sin(Yaw);
        var rotatedX = cosYaw * x + sinYaw * z;
        var rotatedZ = -sinYaw * x + cosYaw * z;
        var cosPitch = Math.Cos(Pitch); var sinPitch = Math.Sin(Pitch);
        var rotatedY = cosPitch * y - sinPitch * rotatedZ;
        rotatedZ = sinPitch * y + cosPitch * rotatedZ;

        const double cameraDistance = 3.2;
        var perspective = cameraDistance / Math.Max(1, cameraDistance + rotatedZ);
        var scale = Math.Min(ActualWidth, ActualHeight) * 0.40 * Zoom;
        var point = new Point(ActualWidth / 2 + PanX + rotatedX * scale * perspective,
            ActualHeight / 2 + PanY - rotatedY * scale * perspective);
        var depth = 1.25 - displayedRadius * 0.25;
        return (point, depth);
    }

    private void DrawAxes(DrawingContext dc, double width, double height)
    {
        var center = new Point(width / 2 + PanX, height / 2 + PanY);
        var extent = Math.Min(width, height) * 0.34;
        dc.DrawLine(AxisPen, new Point(center.X - extent, center.Y), new Point(center.X + extent, center.Y));
        dc.DrawLine(AxisPen, new Point(center.X, center.Y - extent), new Point(center.X, center.Y + extent));
        DrawSmallText(dc, "X", new Point(center.X + extent + 4, center.Y + 3));
        DrawSmallText(dc, "Y", new Point(center.X + 4, center.Y + extent + 4));
    }

    private void DrawLabels(DrawingContext dc, double width, double height)
    {
        var accepted = new List<Point>();
        foreach (var star in LabelCandidates)
        {
            var projected = ProjectStar(star);
            if (!projected.HasValue) continue;
            var item = projected.Value;
            if (!IsVisible(item.point, width, height)) continue;
            var collision = accepted.Exists(point => Math.Abs(point.X - item.point.X) < 92
                && Math.Abs(point.Y - item.point.Y) < 15);
            if (collision && SelectedStar != star) continue;

            var radius = Math.Clamp(2.8 - star.ApparentMagnitude * 0.22, 0.9, 3.5) * item.depth;
            var text = new FormattedText(star.DisplayName, CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight, LabelTypeface, 10, LabelBrush,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(text, new Point(item.point.X + radius + 5, item.point.Y - 8));
            accepted.Add(item.point);
        }

        if (SelectedStar is not null && !LabelCandidates.Contains(SelectedStar))
        {
            var selected = ProjectStar(SelectedStar);
            if (selected is { } item && IsVisible(item.point, width, height))
            {
                var text = new FormattedText(SelectedStar.DisplayName, CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight, LabelTypeface, 10, LabelBrush,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.DrawText(text, new Point(item.point.X + 8, item.point.Y - 8));
            }
        }
    }

    private void DrawSmallText(DrawingContext dc, string text, Point point)
    {
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            LabelTypeface, 10, AxisLabelBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(formatted, point);
    }

    private static bool IsVisible(Point point, double width, double height) =>
        point.X >= -12 && point.Y >= -12 && point.X <= width + 12 && point.Y <= height + 12;

    private static char GetSpectralKey(string spectralClass)
    {
        foreach (var character in spectralClass)
            if (char.IsLetter(character))
                return StarBrushes.ContainsKey(char.ToUpperInvariant(character)) ? char.ToUpperInvariant(character) : '?';
        return '?';
    }

    private static Dictionary<char, Brush> BuildGlowBrushes()
    {
        var result = new Dictionary<char, Brush>();
        foreach (var entry in StarBrushes)
        {
            var color = ((SolidColorBrush)entry.Value).Color;
            result[entry.Key] = Freeze(new SolidColorBrush(Color.FromArgb(34, color.R, color.G, color.B)));
        }
        return result;
    }

    private static Brush Freeze(Brush brush)
    {
        if (brush.CanFreeze) brush.Freeze();
        return brush;
    }

    private static Pen FreezePen(Pen pen)
    {
        if (pen.CanFreeze) pen.Freeze();
        return pen;
    }
}
```

### Problems and critique

- **Draw order is wrong after rotating.** `_visibleStars` is sorted by true distance from Sol (furthest first), and the renderer draws in that order. That is a back-to-front order only for the starting view. Once the chart is rotated, a star that is nearer to the camera can be drawn underneath one that is further away.
- **The axes do not rotate.** `DrawAxes` draws a fixed X/Y cross at the centre of the chart and ignores yaw and pitch, so the cross stays still while the stars rotate. There is no Z axis. The axis lines are therefore decoration, not a reference for orientation.
- **Distances are compressed.** The display radius is `log(1 + r) / log(1 + max)`. This keeps each star's direction but changes how far apart stars look, while the details panel and the nearby list show true distances. The window says the chart is not to scale, but the two can still disagree on screen.
- **Most stars look the same size.** Radius is `clamp(2.8 − 0.22 × mag, 0.9, 3.5)`. Anything fainter than about magnitude 8.6 gets the minimum size, and 1,273 of the 2,000 stars are fainter than magnitude 10. Only 13 stars are bright enough (mag ≤ 1.5) to get a glow. The brightness cue is weak with this data set.
- **Spectral prefixes are not handled.** `GetSpectralKey` takes the first letter it finds, so a subdwarf like `sdM4` gives `S` and a white dwarf like `DA` gives `D`. Both fall into the grey group.
- **The orientation is a convention.** The screen's "up" is the HYG `y` axis and depth is `z`. In HYG, `z` points to the north celestial pole, so the chart's up direction is not celestial north.
- **Picking ignores depth.** A click chooses the nearest projected star within 12 px, without checking which one is in front. When stars overlap on screen, the one picked is effectively arbitrary.
- **Work done on every frame.** Every render projects all stars, creates up to 30 `FormattedText` objects for labels, and creates a new `Pen` for the selected star. `RenderChart` also rebuilds the dust list each time. This may be fine for 2,000 stars, but performance has not been measured. The claim that it avoids lag remains unverified.
- **Simple label collision test.** Labels are skipped if they fall within 92 × 15 px of an already-placed label, which is a rough rule and can hide labels that would have fitted.

---

## Work item 4. Connect data, controls, and selection

### Request summary

The integration work item was to connect the data, window, and renderer, and add filtering, search, mouse and keyboard controls, selection, and error messages.

### Code and output recorded

This code loads and filters stars, updates the renderer, handles mouse and keyboard navigation, distinguishes a click from a drag, selects stars, and updates the details panel.

#### `MainWindow.xaml.cs`

```csharp
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using StarChartDemo.Models;
using StarChartDemo.Services;

namespace StarChartDemo;

public partial class MainWindow : Window
{
    private StarCollection _collection = new();
    private List<Star> _visibleStars = [];
    private List<Star> _labelCandidates = [];
    private double _yaw = 0.45;
    private double _pitch = 0.28;
    private double _zoom = 1.0;
    private double _panX;
    private double _panY;
    private Point _lastMouse;
    private Point _dragStart;
    private bool _rotating;
    private bool _panning;
    private bool _movedSinceDown;
    private Star? _selectedStar;
    private double _maxStarRadius = 1;
    private double _distanceLogDenominator = 1;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadBundledCatalogue();
    }

    private void LoadBundledCatalogue()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "data", "stars.csv");
        try
        {
            _collection = StarCollection.LoadFromCsv(path);
            _visibleStars = _collection.Stars.OrderByDescending(star => star.DistanceLightYears).ToList();
            UpdateCameraDistance();
            UpdateLabelCandidates();
            CountText.Text = $"{_collection.Stars.Count:N0} stars  |  {_collection.ProperlyNamedCount:N0} proper names  |  {_collection.CatalogueNamedCount:N0} catalogue names";
            RenderChart();
            if (_collection.Stars.Count < 2000)
                MessageBox.Show($"Only {_collection.Stars.Count:N0} stars loaded. The assessment asks for at least 2,000.",
                    "Star count check", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not load the bundled star catalogue.\n\n{ex.Message}",
                "Star data error", MessageBoxButton.OK, MessageBoxImage.Error);
            CountText.Text = "No star data loaded";
        }
    }

    private void LoadCsv_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose a HYG-format star CSV",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            _collection = StarCollection.LoadFromCsv(dialog.FileName);
            _selectedStar = null;
            UpdateCameraDistance();
            UpdateCountText();
            ApplyFiltersAndRender();
            if (_collection.Stars.Count < 2000)
                MessageBox.Show($"Loaded {_collection.Stars.Count:N0} stars. The assessment asks for at least 2,000.",
                    "Star count check", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"The file could not be loaded. Check that it has the HYG CSV columns.\n\n{ex.Message}",
                "CSV load error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void UpdateCountText()
    {
        CountText.Text = $"Showing {_visibleStars.Count:N0} / {_collection.Stars.Count:N0} stars  |  {_collection.ProperlyNamedCount:N0} proper names";
    }

    private void UpdateCameraDistance()
    {
        _maxStarRadius = _collection.Stars.Count == 0 ? 1 : _collection.Stars.Max(item =>
            Math.Sqrt(item.X * item.X + item.Y * item.Y + item.Z * item.Z));
        if (_maxStarRadius <= 0) _maxStarRadius = 1;
        _distanceLogDenominator = Math.Log(1 + _maxStarRadius);
    }

    private void Filter_Changed(object sender, RoutedEventArgs e) => ApplyFiltersAndRender();

    private void ApplyFiltersAndRender()
    {
        if (!IsLoaded || _collection.Stars.Count == 0) return;
        var selectedFilter = (NameFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All stars";
        var search = SearchBox.Text.Trim();
        IEnumerable<Star> query = _collection.Stars;
        if (selectedFilter == "Proper names") query = query.Where(star => star.HasProperName);
        else if (selectedFilter == "Catalogue names") query = query.Where(star => !star.HasProperName);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(star => star.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase)
                || star.HygId.ToString(CultureInfo.InvariantCulture).Contains(search, StringComparison.OrdinalIgnoreCase));
        _visibleStars = query.OrderByDescending(star => star.DistanceLightYears).ToList();
        UpdateLabelCandidates();
        UpdateCountText();
        RenderChart();
    }

    private void UpdateLabelCandidates() =>
        _labelCandidates = _visibleStars.OrderBy(star => star.ApparentMagnitude).Take(30).ToList();

    private void RenderChart()
    {
        if (!IsLoaded || ChartCanvas.ActualWidth < 10 || ChartCanvas.ActualHeight < 10) return;
        Renderer.Stars = _visibleStars;
        Renderer.LabelCandidates = _labelCandidates;
        Renderer.SelectedStar = _selectedStar;
        Renderer.ShowLabels = LabelsCheckBox.IsChecked == true;
        Renderer.Yaw = _yaw;
        Renderer.Pitch = _pitch;
        Renderer.Zoom = _zoom;
        Renderer.PanX = _panX;
        Renderer.PanY = _panY;
        Renderer.MaxStarRadius = _maxStarRadius;
        Renderer.DistanceLogDenominator = _distanceLogDenominator;
        Renderer.InvalidateVisual();
    }

    private void SelectStar(Star star)
    {
        _selectedStar = star;
        SelectedName.Text = star.DisplayName;
        SelectedInfo.Text = $"{(star.HasProperName ? "Proper name" : "Catalogue designation: " + star.CatalogueName)}\n" +
            $"Distance: {star.DistanceLightYears:N2} light years\n" +
            $"Brightness: {star.ApparentMagnitude:N2} magnitude\n" +
            $"Spectral class: {star.SpectralClass}\n" +
            $"Coordinates: X {star.X:N2}, Y {star.Y:N2}, Z {star.Z:N2} light years";
        RenderChart();
    }

    private void ChartCanvas_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        _zoom = Math.Clamp(_zoom * (e.Delta > 0 ? 1.12 : 1 / 1.12), 0.25, 8);
        RenderChart();
    }

    private void ChartCanvas_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _rotating = true;
        _lastMouse = _dragStart = e.GetPosition(ChartCanvas);
        _movedSinceDown = false;
        ChartCanvas.CaptureMouse();
    }

    private void ChartCanvas_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_rotating) return;
        var current = e.GetPosition(ChartCanvas);
        if ((current - _dragStart).Length > 3) _movedSinceDown = true;
        _yaw += (current.X - _lastMouse.X) * 0.008;
        _pitch = Math.Clamp(_pitch + (current.Y - _lastMouse.Y) * 0.008, -1.45, 1.45);
        _lastMouse = current;
        RenderChart();
    }

    private void ChartCanvas_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var current = e.GetPosition(ChartCanvas);
        var wasClick = !_movedSinceDown;
        _rotating = false;
        if (!_panning) ChartCanvas.ReleaseMouseCapture();
        if (wasClick)
        {
            var nearest = _visibleStars
                .Select(star => (star, projection: Renderer.ProjectStar(star)))
                .Where(item => item.projection.HasValue)
                .Select(item => (item.star, distance: (item.projection!.Value.point - current).Length))
                .Where(item => item.distance <= 12)
                .OrderBy(item => item.distance)
                .FirstOrDefault();
            if (nearest.star is not null) SelectStar(nearest.star);
        }
    }

    private void ChartCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        _panning = true; _lastMouse = e.GetPosition(ChartCanvas); ChartCanvas.CaptureMouse(); e.Handled = true;
    }

    private void ChartCanvas_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        _panning = false;
        if (!_rotating) ChartCanvas.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void ChartCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_panning) return;
        var current = e.GetPosition(ChartCanvas);
        _panX += current.X - _lastMouse.X;
        _panY += current.Y - _lastMouse.Y;
        _lastMouse = current;
        RenderChart();
    }

    private void ChartCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => RenderChart();

    private void ResetView_Click(object sender, RoutedEventArgs e)
    {
        _yaw = 0.45; _pitch = 0.28; _zoom = 1; _panX = 0; _panY = 0;
        RenderChart();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        const double turn = 0.08;
        switch (e.Key)
        {
            case Key.Left: _yaw -= turn; break;
            case Key.Right: _yaw += turn; break;
            case Key.Up: _pitch = Math.Clamp(_pitch - turn, -1.45, 1.45); break;
            case Key.Down: _pitch = Math.Clamp(_pitch + turn, -1.45, 1.45); break;
            case Key.Add: case Key.OemPlus: _zoom = Math.Min(8, _zoom * 1.12); break;
            case Key.Subtract: case Key.OemMinus: _zoom = Math.Max(0.25, _zoom / 1.12); break;
            default: return;
        }
        RenderChart(); e.Handled = true;
    }
}
```

### Problems and critique

- **Keyboard handling is too broad.** `Window_KeyDown` calls `CancelFlight()` for every key, even keys the chart does not use. It also handles the arrow keys, `+` and `-` for the whole window, and the search box sits inside that window. Arrow keys may rotate the chart instead of moving the cursor in the search box, and `+` / `-` may not be typeable there. This needs to be checked in Visual Studio; this review was based on the code only.
- **Stale details after loading another CSV.** `LoadCsv_Click` sets `_selectedStar` to null but does not reset `SelectedName` and `SelectedInfo`, so the details panel can still show a star from the previous file.
- **A flight is not stopped when a new CSV loads.** `LoadCsv_Click` sets `_currentStar` to null but does not stop `_flightTimer`, so a flight to a star from the old file could carry on.
- **The code-behind is large.** `MainWindow.xaml.cs` is 431 lines and mixes UI events, filtering, the nearest-star maths, the flight animation and the dust. The nearest-star calculation could live in `StarCollection` or its own class, which would make it testable.
- **Magic numbers.** Rotation speeds (0.008 and 0.08), the zoom factor (1.12), the 12 px click distance, 30 labels and 8 nearby stars are written directly in the code.
- **Counts are recalculated.** `ProperlyNamedCount` and `CatalogueNamedCount` run a LINQ count every time they are read. This is cheap at 2,000 stars.
- **Good points.** The click-versus-drag check (3 px threshold) works sensibly and errors from loading are shown in a message box instead of crashing.

### Feature idea — Star Comparison

**Prompt summary (reconstructed, not verbatim):**  
I wanted a small feature for my 3D star chart that I could implement quickly and explain clearly in a viva. I asked for a suitable idea and what it would do.

**AI response summary:**  
AI suggested a Star Comparison feature. It allows the user to choose two stars and compare their distance from Sol and apparent magnitude, and shows which is closer and which appears brighter.

**How I used it:**  
I used the suggested idea and AI’s code guidance to add controls for selecting stars A and B, displaying their comparison, and clearing it. I ran the app and checked the comparison display.