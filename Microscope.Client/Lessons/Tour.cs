namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Lessons;

/// <summary>A stop of the guided tour: a structure, shown on its first example in the image.</summary>
public sealed record TourStep(ViewerImage Image, ViewerAnnotation Annotation);

/// <summary>Walks through every annotated structure, image by image, in the order set by the lab.</summary>
public sealed class Tour(IEnumerable<ViewerImage> images)
{
    public IReadOnlyList<TourStep> Steps { get; } = images
        .SelectMany(image => image.Marks
            .DistinctBy(mark => mark.Label, StringComparer.CurrentCultureIgnoreCase)
            .Select(mark => new TourStep(image, mark)))
        .ToList();

    public int Index { get; private set; }
    public TourStep Current => Steps[Index];
    public bool IsFirst => Index == 0;
    public bool IsLast => Index == Steps.Count - 1;

    public void Next() => Index = Math.Min(Index + 1, Steps.Count - 1);
    public void Previous() => Index = Math.Max(Index - 1, 0);
}
