using UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Client.Lessons;

/// <summary>Asks the student to point at a structure of an image.</summary>
public sealed record Question(ViewerImage Image, string Label)
{
    public IEnumerable<ViewerAnnotation> Examples => Image.Marks.Where(mark => mark.Is(Label));
}

/// <summary>What the student pointed at. Instead is the structure found there when it wasn't the right one.</summary>
public sealed record Answer(bool IsCorrect, string? Instead = null);

/// <summary>
/// A round of questions, one for each structure of each image, in random order but without jumping
/// back and forth between images.
/// </summary>
public sealed class Practice
{
    public Practice(IEnumerable<ViewerImage> images, Random random)
    {
        var byImage = images
            .Select(image => image.Marks
                .Select(mark => mark.Label)
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .Select(label => new Question(image, label))
                .ToArray())
            .ToArray();
        random.Shuffle(byImage);
        foreach (var questions in byImage) random.Shuffle(questions);
        Questions = byImage.SelectMany(questions => questions).ToList();
    }

    public IReadOnlyList<Question> Questions { get; }
    public int Index { get; private set; }
    public Question? Current => Index < Questions.Count ? Questions[Index] : null;

    /// <summary>The last answer to the current question.</summary>
    public Answer? LastAnswer { get; private set; }

    /// <summary>Whether the current question was answered correctly or given up.</summary>
    public bool IsResolved { get; private set; }

    public bool WasRevealed { get; private set; }

    /// <summary>Questions answered correctly at the first attempt.</summary>
    public int Score { get; private set; }

    /// <param name="point">Where the student pointed, in pixels of the image.</param>
    /// <param name="tolerance">How far from a structure still counts, in pixels of the image.</param>
    public void Point(Point point, double tolerance)
    {
        if (Current is not { } question || IsResolved) return;

        var isFirstAttempt = LastAnswer is null;
        if (question.Examples.Any(mark => mark.Contains(question.Image, point, tolerance)))
        {
            LastAnswer = new Answer(true);
            IsResolved = true;
            if (isFirstAttempt) Score++;
            return;
        }

        var instead = question.Image.Marks
            .Where(mark => mark.Contains(question.Image, point))
            .MinBy(mark => mark.Radius);
        LastAnswer = new Answer(false, instead?.Label);
    }

    /// <summary>Gives up on the current question.</summary>
    public void Reveal()
    {
        if (Current is null || IsResolved) return;
        IsResolved = WasRevealed = true;
        LastAnswer = null;
    }

    public void Next()
    {
        if (!IsResolved) return;
        Index++;
        LastAnswer = null;
        IsResolved = WasRevealed = false;
    }
}
