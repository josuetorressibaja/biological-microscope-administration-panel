using System.Globalization;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

/// <summary>Lengths in micrometers, as shown to the user.</summary>
public static class Length
{
    /// <summary>Three significant digits, in mm from 1000 µm up. Uses a decimal comma, as in Costa Rica.</summary>
    public static string Format(double microns)
    {
        var (value, unit) = microns >= 1000 ? (microns / 1000, "mm") : (microns, "µm");
        var format = value switch { >= 100 => "0", >= 10 => "0.#", _ => "0.##" };
        return value.ToString(format, CultureInfo.InvariantCulture).Replace('.', ',') + " " + unit;
    }
}

/// <summary>Scale bar: a round length and how wide it is on screen.</summary>
public readonly record struct ScaleBar(double Microns, double Width)
{
    /// <summary>The longest bar of 1, 2 or 5 × 10ⁿ µm that fits in <paramref name="maxWidth"/> screen pixels.</summary>
    public static ScaleBar Fit(double micronsPerScreenPixel, double maxWidth)
    {
        var longest = micronsPerScreenPixel * maxWidth;
        var power = Math.Pow(10, Math.Floor(Math.Log10(longest)));
        var step = (longest / power) switch { >= 5 => 5, >= 2 => 2, _ => 1 };
        return new ScaleBar(step * power, step * power / micronsPerScreenPixel);
    }
}
