using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Tests.Unit.ValueObjects;

public class MicronsPerPixelTests
{
    [Fact]
    public void TryCreate_ValuesAtTheLimits_ReturnsTrue()
    {
        Assert.True(MicronsPerPixel.TryCreate(MicronsPerPixel.Min, out _));
        Assert.True(MicronsPerPixel.TryCreate(MicronsPerPixel.Max, out _));
    }

    [Fact]
    public void TryCreate_ValuesOutsideTheLimits_ReturnsFalse()
    {
        Assert.False(MicronsPerPixel.TryCreate(0m, out _));
        Assert.False(MicronsPerPixel.TryCreate(-0.25m, out _));
        Assert.False(MicronsPerPixel.TryCreate(MicronsPerPixel.Max + 0.1m, out _));
    }

    [Fact]
    public void Create_ExtraDecimals_AreRounded()
    {
        Assert.Equal(0.12346m, MicronsPerPixel.Create(0.1234567m).Value);
    }

    [Fact]
    public void Create_InvalidValue_ThrowsValidationExceptionWithExpectedMessage()
    {
        var exception = Assert.Throws<ValidationException>(() => MicronsPerPixel.Create(0m));
        Assert.Equal("Microns per pixel must be between 0.001 and 100.", exception.Message);
    }

    [Fact]
    public void Equals_ComparesByValue()
    {
        Assert.Equal(MicronsPerPixel.Create(0.25m), MicronsPerPixel.Create(0.250m));
        Assert.NotEqual(MicronsPerPixel.Create(0.25m), MicronsPerPixel.Create(0.5m));
    }
}
