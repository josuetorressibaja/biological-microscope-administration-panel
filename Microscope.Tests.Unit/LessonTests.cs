using UCR.EB.BioMicroscopeAdmin.Microscope.Client;
using UCR.EB.BioMicroscopeAdmin.Microscope.Client.Lessons;
using UCR.EB.BioMicroscopeAdmin.Microscope.Client.Optics;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Tests.Unit;

public class LessonTests
{
    private static ViewerImage Image(int id, params ViewerAnnotation[] marks) =>
        new(id, "", "", 1000, 500, 40, 0.15, [.. marks]);

    private static ViewerAnnotation Mark(string label, double x, double y, double radius = 0.05) =>
        new(0, label, null, x, y, radius);

    // Núcleo sits inside Célula.
    private static readonly ViewerImage Cell =
        Image(1, Mark("Célula", 0.5, 0.5, 0.2), Mark("Núcleo", 0.5, 0.5), Mark("Pared", 0.9, 0.5), Mark("pared", 0.1, 0.5));

    private static Practice PracticeOf(string label)
    {
        var practice = new Practice([Cell], new Random(1));
        while (practice.Current!.Label != label)
        {
            practice.Reveal();
            practice.Next();
        }
        return practice;
    }

    [Fact]
    public void Tour_StopsOncePerStructure_InOrder()
    {
        var tour = new Tour([Image(1), Cell, Image(2, Mark("Núcleo", 0.2, 0.2))]);

        Assert.Equal([(1, "Célula"), (1, "Núcleo"), (1, "Pared"), (2, "Núcleo")],
            tour.Steps.Select(s => (s.Image.Id, s.Annotation.Label)));
    }

    [Fact]
    public void Tour_DoesNotGoPastItsEnds()
    {
        var tour = new Tour([Image(1, Mark("A", 0, 0), Mark("B", 1, 1))]);

        tour.Previous();
        Assert.True(tour.IsFirst);
        tour.Next();
        tour.Next();
        Assert.True(tour.IsLast);
        Assert.Equal("B", tour.Current.Annotation.Label);
    }

    [Fact]
    public void Practice_AsksOncePerStructure_WithoutJumpingBetweenImages()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var practice = new Practice([Cell, Image(2, Mark("A", 0, 0), Mark("B", 1, 1)), Image(3)], new Random(seed));

            Assert.Equal(5, practice.Questions.Count);
            var images = practice.Questions.Select(q => q.Image.Id).ToList();
            Assert.Equal(images.OrderBy(id => images.IndexOf(id)), images);
        }
    }

    [Fact]
    public void Practice_AnyExampleIsRight()
    {
        var practice = PracticeOf("Pared");

        practice.Point(new Point(110, 260), 0);

        Assert.True(practice.IsResolved);
        Assert.True(practice.LastAnswer!.IsCorrect);
        Assert.Equal(1, practice.Score);
    }

    [Fact]
    public void Practice_AStructureInsideAnother_CountsAsBoth()
    {
        var practice = PracticeOf("Célula");
        practice.Point(new Point(500, 250), 0);
        Assert.True(practice.LastAnswer!.IsCorrect);
    }

    [Fact]
    public void Practice_WrongStructure_SaysWhatItIs_AndLosesThePoint()
    {
        var practice = PracticeOf("Pared");

        practice.Point(new Point(500, 250), 0);
        Assert.Equal(new Answer(false, "Núcleo"), practice.LastAnswer); // the most specific one
        Assert.False(practice.IsResolved);

        practice.Point(new Point(900, 250), 0);
        Assert.True(practice.IsResolved);
        Assert.Equal(0, practice.Score);
    }

    [Fact]
    public void Practice_ToleranceHelpsNearMisses()
    {
        var practice = PracticeOf("Núcleo");

        practice.Point(new Point(555, 250), tolerance: 0);
        Assert.False(practice.IsResolved);
        practice.Point(new Point(555, 250), tolerance: 10);
        Assert.True(practice.IsResolved);
    }

    [Fact]
    public void Practice_CannotBeSkippedOrAnsweredAfterRevealing()
    {
        var practice = PracticeOf("Pared");
        var index = practice.Index;

        practice.Next();
        Assert.Equal(index, practice.Index);

        practice.Reveal();
        practice.Point(new Point(900, 250), 0);
        Assert.Equal(0, practice.Score);
        Assert.True(practice.WasRevealed);
    }

    [Fact]
    public void Practice_EndsAfterTheLastQuestion()
    {
        var practice = new Practice([Image(1, Mark("A", 0.5, 0.5))], new Random(1));
        practice.Point(new Point(500, 250), 0);
        practice.Next();

        Assert.Null(practice.Current);
        practice.Point(new Point(500, 250), 0); // ignored
        Assert.Equal(1, practice.Score);
    }
}
