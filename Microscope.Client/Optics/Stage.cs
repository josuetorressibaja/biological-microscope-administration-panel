namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

/// <summary>Keeps the same spot of the specimen under the lens when the image changes.</summary>
public static class Stage
{
    /// <summary>
    /// Position in <paramref name="to"/> of the spot at <paramref name="position"/> in <paramref name="from"/>.
    /// Images of a slide share their center, so with calibration the offset is converted through
    /// micrometers; without it the relative position is kept. Reached is false when the spot is outside
    /// the new image, and then the position is the nearest edge.
    /// </summary>
    public static (Point Position, bool Reached) Move(ViewerImage from, Point position, ViewerImage to)
    {
        double x, y;
        if (from.MicronsPerPixel is { } fromScale && to.MicronsPerPixel is { } toScale)
        {
            x = to.Width / 2.0 + (position.X - from.Width / 2.0) * fromScale / toScale;
            y = to.Height / 2.0 + (position.Y - from.Height / 2.0) * fromScale / toScale;
        }
        else
        {
            x = position.X / from.Width * to.Width;
            y = position.Y / from.Height * to.Height;
        }

        var clamped = new Point(Math.Clamp(x, 0, to.Width), Math.Clamp(y, 0, to.Height));
        return (clamped, clamped.DistanceTo(new Point(x, y)) < 1);
    }
}
