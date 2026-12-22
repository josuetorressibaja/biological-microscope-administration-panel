using Microsoft.Extensions.Configuration;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Storage;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Tests.Unit.Services;

public class S3StorageSettingsTests
{
    private static IConfiguration Configuration(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(v => "Storage:S3:" + v.Key, v => (string?)v.Value))
            .Build();

    [Fact]
    public void FromConfiguration_NothingSet_ReturnsNull() =>
        Assert.Null(S3StorageSettings.FromConfiguration(Configuration(("Bucket", ""))));

    [Fact]
    public void FromConfiguration_PartiallySet_ThrowsNamingWhatIsMissing()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => S3StorageSettings.FromConfiguration(
            Configuration(("ServiceUrl", "https://r2.example"), ("Bucket", "slides"), ("AccessKey", "a"))));

        Assert.Contains("Storage:S3:SecretKey", exception.Message);
        Assert.DoesNotContain("Storage:S3:Bucket", exception.Message);
    }
}
