using UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Auth;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Tests.Unit.Dtos;

public class UserSessionTests
{
    private static readonly DateTime Expiry = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    public void IsExpired_ComparesAgainstExpiry(int minutesFromExpiry, bool expected)
    {
        var session = new UserSession("t", Expiry, "a@test.local", []);
        Assert.Equal(expected, session.IsExpired(Expiry.AddMinutes(minutesFromExpiry)));
    }

    [Fact]
    public void IsAdmin_TrueOnlyForAdminRole()
    {
        Assert.True(new UserSession("t", Expiry, "a", ["Admin"]).IsAdmin);
        Assert.False(new UserSession("t", Expiry, "a", ["Viewer"]).IsAdmin);
    }
}
