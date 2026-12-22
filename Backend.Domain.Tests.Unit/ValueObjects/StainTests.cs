using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Exceptions;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Tests.Unit.ValueObjects;

public class StainTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryCreate_EmptyValue_ReturnsFalse(string? value)
    {
        Assert.False(Stain.TryCreate(value, out var result));
        Assert.Null(result);
    }

    [Fact]
    public void TryCreate_LengthLimit_IsEnforcedAfterTrimming()
    {
        Assert.True(Stain.TryCreate($" {new string('a', Stain.MaxLength)} ", out _));
        Assert.False(Stain.TryCreate(new string('a', Stain.MaxLength + 1), out _));
    }

    [Fact]
    public void Create_ValidValue_IsTrimmed()
    {
        Assert.Equal("Gram", Stain.Create("  Gram ").Value);
    }

    [Fact]
    public void Create_InvalidValue_ThrowsValidationException()
    {
        Assert.Throws<ValidationException>(() => Stain.Create(""));
    }

    [Fact]
    public void Equals_ComparesByValue()
    {
        Assert.Equal(Stain.Create("Gram"), Stain.Create("Gram"));
        Assert.NotEqual(Stain.Create("Gram"), Stain.Create("Safranina"));
    }
}
