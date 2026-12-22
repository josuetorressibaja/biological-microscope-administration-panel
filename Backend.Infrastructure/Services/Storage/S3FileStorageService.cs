using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Storage;

/// <summary>Stores files in a private S3-compatible bucket, such as Cloudflare R2 or MinIO.</summary>
internal sealed class S3FileStorageService(S3StorageSettings settings) : IFileStorageService, IDisposable
{
    private const int MaxParallelDeletes = 8;

    private readonly AmazonS3Client _client = new(
        new BasicAWSCredentials(settings.AccessKey, settings.SecretKey),
        new AmazonS3Config
        {
            ServiceURL = settings.ServiceUrl,
            AuthenticationRegion = "auto",
            ForcePathStyle = true,
            // R2 doesn't implement the checksums that the SDK adds by default.
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        });

    // R2 doesn't support the SDK's streaming signature either. Skipping it requires HTTPS.
    private readonly bool _disablePayloadSigning =
        settings.ServiceUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    public async Task<string> SaveAsync(Stream fileStream, string fileName)
    {
        var key = StoragePaths.NewKey(fileName);
        await PutAsync(key, fileStream, CancellationToken.None);
        return StoragePaths.ToUrl(key);
    }

    public Task SaveDerivedAsync(string fileUrl, string derivedName, Stream content, CancellationToken cancellationToken = default) =>
        PutAsync(StoragePaths.DerivedFolder(fileUrl) + derivedName, content, cancellationToken);

    public async Task<Stream?> OpenAsync(string fileUrl, string? derivedName = null, CancellationToken cancellationToken = default)
    {
        var key = derivedName is null ? StoragePaths.ToKey(fileUrl) : StoragePaths.DerivedFolder(fileUrl) + derivedName;
        try
        {
            var response = await _client.GetObjectAsync(settings.Bucket, key, cancellationToken);
            return response.ResponseStream;
        }
        // Only a missing key: a missing bucket is also a 404, but it is a configuration error.
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound && ex.ErrorCode == "NoSuchKey")
        {
            return null;
        }
    }

    public async Task DeleteAsync(string fileUrl)
    {
        var request = new ListObjectsV2Request { BucketName = settings.Bucket, Prefix = StoragePaths.DerivedFolder(fileUrl) };
        ListObjectsV2Response page;
        do
        {
            page = await _client.ListObjectsV2Async(request);
            await Parallel.ForEachAsync(page.S3Objects ?? [],
                new ParallelOptions { MaxDegreeOfParallelism = MaxParallelDeletes },
                async (item, ct) => await _client.DeleteObjectAsync(settings.Bucket, item.Key, ct));
            request.ContinuationToken = page.NextContinuationToken;
        } while (page.IsTruncated == true);

        await _client.DeleteObjectAsync(settings.Bucket, StoragePaths.ToKey(fileUrl));
    }

    public void Dispose() => _client.Dispose();

    private Task PutAsync(string key, Stream content, CancellationToken cancellationToken) =>
        _client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = settings.Bucket,
            Key = key,
            InputStream = content,
            AutoCloseStream = false,
            DisablePayloadSigning = _disablePayloadSigning,
        }, cancellationToken);
}
