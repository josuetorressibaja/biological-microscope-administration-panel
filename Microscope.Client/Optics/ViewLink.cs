using System.Globalization;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

/// <summary>
/// An exact view, as kept in the page's address so it can be shared: which image, the center as a
/// fraction of its size, and the zoom relative to the whole field.
/// </summary>
public sealed record ViewLink(int? Objective, int? ImageId, double X, double Y, double Zoom)
{
    public static readonly ViewLink Default = new(null, null, 0.5, 0.5, 1);
    public const double MaxZoom = 100;

    /// <summary>Reads a query string. Anything missing or malformed falls back to the default view.</summary>
    public static ViewLink Parse(string uri)
    {
        var values = new Dictionary<string, string>();
        var query = uri.IndexOf('?') is >= 0 and var start ? uri[(start + 1)..].Split('#')[0] : "";
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length == 2) values[parts[0]] = parts[1];
        }

        int? Integer(string key) =>
            values.TryGetValue(key, out var text) && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
                ? value : null;
        double Number(string key, double fallback, double min, double max) =>
            values.TryGetValue(key, out var text)
            && double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            && double.IsFinite(value) // "NaN" parses
                ? Math.Clamp(value, min, max) : fallback;

        return new ViewLink(Integer("obj"), Integer("img"),
            Number("x", Default.X, 0, 1), Number("y", Default.Y, 0, 1), Number("z", Default.Zoom, 1, MaxZoom));
    }

    public string ToQuery() => string.Create(CultureInfo.InvariantCulture,
        $"?{(Objective is not null ? $"obj={Objective}" : $"img={ImageId}")}&x={X:0.####}&y={Y:0.####}&z={Zoom:0.##}");
}
