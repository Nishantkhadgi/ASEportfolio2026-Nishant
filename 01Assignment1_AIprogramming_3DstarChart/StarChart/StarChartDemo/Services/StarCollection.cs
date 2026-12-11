using System.Globalization;
using System.IO;
using StarChartDemo.Models;

namespace StarChartDemo.Services;

/// <summary>Loads, stores, and filters star records from a local CSV file.</summary>
public sealed class StarCollection
{
    private const double ParsecsToLightYears = 3.26156;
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

        string[] required = ["ra", "dec", "dist", "mag", "x", "y", "z"];
        var missing = required.Where(name => !headers.ContainsKey(name)).ToList();
        var hygIdColumn = headers.ContainsKey("hyg") ? "hyg" : headers.ContainsKey("id") ? "id" : "";
        if (hygIdColumn.Length == 0) missing.Add("hyg (or id)");
        if (missing.Count > 0)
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

                var hygId = Integer(hygIdColumn);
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
                    // HYG stores distance and Cartesian coordinates in parsecs.
                    // Convert once so the app's model and UI consistently use light-years.
                    DistanceLightYears = Number("dist") * ParsecsToLightYears,
                    ApparentMagnitude = Number("mag", 6),
                    SpectralClass = string.IsNullOrWhiteSpace(Get("spect")) ? "Unknown" : Get("spect"),
                    ColourIndex = double.TryParse(Get("ci"), NumberStyles.Float, CultureInfo.InvariantCulture, out var ci)
                        ? ci : null,
                    X = Number("x") * ParsecsToLightYears,
                    Y = Number("y") * ParsecsToLightYears,
                    Z = Number("z") * ParsecsToLightYears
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
