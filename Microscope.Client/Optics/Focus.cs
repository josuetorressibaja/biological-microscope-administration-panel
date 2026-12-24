namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

/// <summary>
/// Simulated focus. The coarse and fine knobs move the stage, and the image blurs as it gets away from
/// the specimen's plane; the higher the objective, the thinner the slice that looks sharp.
/// </summary>
public sealed class Focus
{
    public const double CoarseRange = 100;
    public const double FineRange = 8;
    public const double MaxBlur = 24;

    public double Coarse { get; set; }
    public double Fine { get; set; }

    /// <summary>Stage height at which the specimen is sharp.</summary>
    public double Plane { get; private set; }

    /// <summary>Blur radius in screen pixels.</summary>
    public double Blur(int? objective)
    {
        var distance = Math.Abs(Coarse + Fine - Plane);
        var blur = distance / DepthOfField(objective);
        return blur < 0.3 ? 0 : Math.Min(blur, MaxBlur);
    }

    /// <summary>Loses the focus on purpose, so the student has to find it again.</summary>
    public void Lose(Random random)
    {
        Fine = 0;
        Coarse = 0;
        // Always far enough to notice, and not on a whole step, so the fine knob is needed too.
        Plane = (random.Next(2) == 0 ? -1 : 1) * (35 + random.NextDouble() * 50);
    }

    public void Restore()
    {
        Coarse = Fine = Plane = 0;
    }

    private static double DepthOfField(int? objective) => objective switch
    {
        <= 4 => 6,
        <= 10 => 3,
        <= 40 => 1.2,
        100 => 0.6,
        _ => 3,
    };
}
