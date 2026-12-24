using Amazon.Runtime;
using Amazon.S3;
using Microsoft.AspNetCore.Hosting;
using Testcontainers.Minio;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

/// <summary>Same API, but storing files in an S3-compatible bucket (MinIO), as production does with Cloudflare R2.</summary>
public sealed class S3ApiFactory : ApiFactory
{
    private const string Bucket = "slides";

    private readonly MinioContainer _minio = new MinioBuilder()
        .WithImage("pgsty/minio:RELEASE.2026-08-04T00-00-00Z")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Storage:S3:ServiceUrl", _minio.GetConnectionString());
        builder.UseSetting("Storage:S3:Bucket", Bucket);
        builder.UseSetting("Storage:S3:AccessKey", _minio.GetAccessKey());
        builder.UseSetting("Storage:S3:SecretKey", _minio.GetSecretKey());
    }

    public override async Task InitializeAsync()
    {
        await _minio.StartAsync();
        using var client = CreateS3Client();
        await client.PutBucketAsync(Bucket);
        await base.InitializeAsync();
    }

    protected override async Task DisposeAllAsync()
    {
        await base.DisposeAllAsync();
        await _minio.DisposeAsync();
    }

    public override async Task<int> CountStoredFilesAsync(string name)
    {
        using var client = CreateS3Client();
        var objects = await client.ListObjectsV2Async(new() { BucketName = Bucket });
        return objects.S3Objects?.Count(o => o.Key.Contains(name)) ?? 0;
    }

    private AmazonS3Client CreateS3Client() => new(
        new BasicAWSCredentials(_minio.GetAccessKey(), _minio.GetSecretKey()),
        new AmazonS3Config { ServiceURL = _minio.GetConnectionString(), ForcePathStyle = true });
}

[CollectionDefinition(Name)]
public sealed class S3ApiCollection : ICollectionFixture<S3ApiFactory>
{
    public const string Name = "api-s3";
}
