namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

/// <summary>Assigns the images of a slide to the objectives of the microscope.</summary>
public sealed class Revolver
{
    public static readonly IReadOnlyList<int> Objectives = [4, 10, 40, 100];

    private readonly Dictionary<int, ViewerImage> _byObjective = [];

    /// <param name="images">In display order: the first one of each objective is the one in the revolver.</param>
    public Revolver(IEnumerable<ViewerImage> images)
    {
        foreach (var image in images)
            if (image.Objective is not { } objective || !_byObjective.TryAdd(objective, image))
                Others.Add(image);
    }

    /// <summary>Images without an objective, or whose objective was already taken.</summary>
    public List<ViewerImage> Others { get; } = [];

    /// <summary>Every image, from the lowest objective up, as one would look at a slide.</summary>
    public IEnumerable<ViewerImage> All => _byObjective.OrderBy(p => p.Key).Select(p => p.Value).Concat(Others);

    public ViewerImage? At(int objective) => _byObjective.GetValueOrDefault(objective);

    /// <summary>The image a link points to; by default the lowest objective, where one starts looking.</summary>
    public ViewerImage? Find(ViewLink link) =>
        (link.Objective is { } objective ? At(objective) : null)
        ?? All.FirstOrDefault(i => i.Id == link.ImageId)
        ?? All.FirstOrDefault();

    /// <summary>Link to an image. Prefers the objective, which survives replacing the image with a better one.</summary>
    public ViewLink LinkTo(ViewerImage image, Point center, double zoom) => new(
        image.Objective is { } objective && At(objective)?.Id == image.Id ? image.Objective : null, image.Id,
        center.X / image.Width, center.Y / image.Height, zoom);
}
