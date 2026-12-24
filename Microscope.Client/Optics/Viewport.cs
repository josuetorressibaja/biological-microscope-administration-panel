namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

/// <summary>The part of an image on screen. Scale is image pixels per screen pixel.</summary>
public sealed record Viewport(double CenterX, double CenterY, double Scale, double Width, double Height)
{
    public Point Center => new(CenterX, CenterY);

    /// <summary>Screen position of a point of the image.</summary>
    public Point ToScreen(Point image) =>
        new((image.X - CenterX) / Scale + Width / 2, (image.Y - CenterY) / Scale + Height / 2);
}
