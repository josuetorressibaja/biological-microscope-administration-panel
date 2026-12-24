namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

/// <summary>A position in pixels, of the image or of the screen.</summary>
public readonly record struct Point(double X, double Y)
{
    public double DistanceTo(Point other) => Math.Sqrt(Math.Pow(X - other.X, 2) + Math.Pow(Y - other.Y, 2));
}
