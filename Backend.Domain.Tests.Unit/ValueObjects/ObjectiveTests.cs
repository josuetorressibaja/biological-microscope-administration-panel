using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Tests.Unit.ValueObjects;

public class ObjectiveTests
{
    [Theory]
    [InlineData(4)]
    [InlineData(10)]
    [InlineData(40)]
    [InlineData(100)]
    public void TryCreate_AllowedMagnification_ReturnsTrue(int value)
    {
        Assert.True(Objective.TryCreate(value, out var result));
        Assert.Equal(value, result!.Value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-4)]
    [InlineData(20)]
    public void TryCreate_OtherMagnification_ReturnsFalse(int value)
    {
        Assert.False(Objective.TryCreate(value, out var result));
        Assert.Null(result);
    }

    [Fact]
    public void Create_InvalidValue_ThrowsValidationExceptionWithExpectedMessage()
    {
        var exception = Assert.Throws<ValidationException>(() => Objective.Create(20));
        Assert.Equal("Objective must be one of: 4, 10, 40, 100.", exception.Message);
    }

    [Fact]
    public void Equals_ComparesByValue()
    {
        Assert.Equal(Objective.Create(40), Objective.Create(40));
        Assert.NotEqual(Objective.Create(40), Objective.Create(100));
    }
}
