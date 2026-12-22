using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Tests.Unit.ValueObjects;

public class AnnotationValueObjectsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Label_Empty_IsRejected(string? value)
    {
        Assert.False(AnnotationLabel.TryCreate(value, out _));
        Assert.Throws<ValidationException>(() => AnnotationLabel.Create(value));
    }

    [Fact]
    public void Label_IsTrimmed_AndLimited()
    {
        Assert.Equal(AnnotationLabel.Create("Núcleo"), AnnotationLabel.Create("  Núcleo "));
        Assert.False(AnnotationLabel.TryCreate(new string('a', AnnotationLabel.MaxLength + 1), out _));
    }

    [Theory]
    [InlineData(0, 1, AnnotationArea.MinRadius)]
    [InlineData(0.5, 0.5, AnnotationArea.MaxRadius)]
    public void Area_WithinLimits_IsAccepted(double x, double y, double radius) =>
        Assert.True(AnnotationArea.TryCreate(x, y, radius, out _));

    [Theory]
    [InlineData(-0.01, 0.5, 0.1)]
    [InlineData(0.5, 1.01, 0.1)]
    [InlineData(0.5, 0.5, 0)]
    [InlineData(0.5, 0.5, 0.51)]
    [InlineData(double.NaN, 0.5, 0.1)]
    [InlineData(0.5, 0.5, double.NaN)]
    public void Area_OutsideLimits_IsRejected(double x, double y, double radius)
    {
        Assert.False(AnnotationArea.TryCreate(x, y, radius, out _));
        Assert.Throws<ValidationException>(() => AnnotationArea.Create(x, y, radius));
    }
}
