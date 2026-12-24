using System.Net;
using System.Net.Http.Json;
using UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public class LocalImagePipelineTests(ApiFactory api) : ImagePipelineTests(api)
{
    private readonly ApiFactory _api = api;

    [Fact]
    public async Task LocalUploadsFolder_IsNotServedDirectly()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads"));
        var file = Path.Combine(folder.FullName, "direct.png");
        await File.WriteAllBytesAsync(file, TestData.TinyPng());
        try
        {
            Assert.Equal(HttpStatusCode.NotFound, (await _api.AdminClient().GetAsync("/uploads/direct.png")).StatusCode);
        }
        finally
        {
            File.Delete(file);
        }
    }
}

[Collection(S3ApiCollection.Name)]
public class S3ImagePipelineTests(S3ApiFactory api) : ImagePipelineTests(api);

/// <summary>
/// From upload to cleanup: background processing, who can see the files and what is left after deleting.
/// Runs against both storages; tests of a collection run one at a time.
/// </summary>
public abstract class ImagePipelineTests(ApiFactory api)
{
    private async Task<(HttpClient Admin, SlideResponse Slide, ImageResponse Image)> UploadAsync(MultipartFormDataContent? form = null)
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        return (admin, slide, await TestData.UploadAndProcessAsync(admin, slide.Id, form ?? TestData.ImageForm(1)));
    }

    private static async Task<string> MediaTokenAsync(HttpClient user) =>
        (await (await user.PostAsync("/api/media-token", null)).ReadAsync<MediaTokenResponse>()).Token;

    [Fact]
    public async Task UploadedImage_IsProcessedInTheBackground()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);

        var response = await admin.PostAsync($"/api/slides/{slide.Id}/images", TestData.ImageForm(1));
        var uploaded = await response.ReadAsync<ImageResponse>();
        var processed = await TestData.WaitUntilProcessedAsync(admin, slide.Id, uploaded.Id);

        Assert.Equal(("Processing", null), (uploaded.Status, uploaded.ThumbnailUrl));
        Assert.Equal(("Ready", 1, 1), (processed.Status, processed.Width, processed.Height));
    }

    [Fact]
    public async Task PublishedSlide_ServesThumbnailAndTilesToAnyone_ButNotTheOriginal()
    {
        var (admin, slide, image) = await UploadAsync();
        (await admin.PutAsJsonAsync($"/api/slides/{slide.Id}/publication", new { isPublished = true })).EnsureSuccessStatusCode();
        var anonymous = api.CreateClient();

        var thumbnail = await anonymous.GetAsync(image.ThumbnailUrl);
        var descriptor = await anonymous.GetAsync($"/media/{image.Id}/tiles.dzi");
        var tile = await anonymous.GetAsync($"/media/{image.Id}/tiles_files/0/0_0.jpg");
        var original = await anonymous.GetAsync(image.FileUrl);

        Assert.Equal((HttpStatusCode.OK, "image/jpeg"), (thumbnail.StatusCode, thumbnail.Content.Headers.ContentType?.MediaType));
        Assert.True(thumbnail.Headers.CacheControl!.Public);
        Assert.Contains("TileSize=\"254\"", await descriptor.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, tile.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, original.StatusCode);
    }

    [Fact]
    public async Task Draft_IsServedOnlyWithAMediaToken()
    {
        var (_, _, image) = await UploadAsync();
        var token = await MediaTokenAsync(api.ViewerClient());
        var anonymous = api.CreateClient();

        var withoutToken = await anonymous.GetAsync(image.ThumbnailUrl);
        var withSessionToken = await anonymous.GetAsync($"{image.ThumbnailUrl}?token={api.AdminToken}");
        var thumbnail = await anonymous.GetAsync($"{image.ThumbnailUrl}?token={token}");
        var original = await anonymous.GetAsync($"{image.FileUrl}?token={token}");

        Assert.Equal(HttpStatusCode.NotFound, withoutToken.StatusCode);
        Assert.True(withoutToken.Headers.CacheControl!.NoStore);
        Assert.Equal(HttpStatusCode.NotFound, withSessionToken.StatusCode);
        Assert.Equal(HttpStatusCode.OK, thumbnail.StatusCode);
        Assert.True(thumbnail.Headers.CacheControl!.Private);
        Assert.Equal("image/png", original.Content.Headers.ContentType?.MediaType);
        Assert.Equal(TestData.TinyPng(), await original.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task MediaToken_RequiresSignIn_AndDoesNotOpenTheApi()
    {
        var token = await MediaTokenAsync(api.AdminClient());

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.CreateClient().PostAsync("/api/media-token", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.CreateClient(token).GetAsync("/api/groups")).StatusCode);
    }

    [Theory]
    [InlineData("tiles_files/99/0_0.jpg")]
    [InlineData("..%2F..%2Fappsettings.json")]
    [InlineData("other.jpg")]
    [InlineData("")]
    public async Task UnknownMediaFile_Returns404(string file)
    {
        var (admin, _, image) = await UploadAsync();
        var response = await admin.GetAsync($"/media/{image.Id}/{file}?token={await MediaTokenAsync(admin)}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task NotAnImage_Fails_IsHiddenFromThePublic_AndCanBeRetried()
    {
        var (admin, slide, image) = await UploadAsync(TestData.ImageForm(1, "page.html", content: "<script></script>"u8.ToArray()));
        (await admin.PutAsJsonAsync($"/api/slides/{slide.Id}/publication", new { isPublished = true })).EnsureSuccessStatusCode();

        var publicSlide = await api.CreateClient().GetFromJsonAsync<PublicSlideResponse>($"/api/public/slides/{slide.Id}");
        var original = await admin.GetAsync($"{image.FileUrl}?token={await MediaTokenAsync(admin)}");
        var retry = await admin.PostAsync($"/api/images/{image.Id}/reprocess", null);
        var afterRetry = await TestData.WaitUntilProcessedAsync(admin, slide.Id, image.Id);

        Assert.Equal(("Failed", "InvalidImage"), (image.Status, image.ProcessingError));
        Assert.Empty(publicSlide!.Images);
        // Never rendered as a page of our own site.
        Assert.Equal("attachment", original.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(HttpStatusCode.Accepted, retry.StatusCode);
        Assert.Equal("Failed", afterRetry.Status);
    }

    [Fact]
    public async Task ReadyImage_CannotBeReprocessed()
    {
        var (admin, _, image) = await UploadAsync();

        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/images/{image.Id}/reprocess", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"/api/images/{int.MaxValue}/reprocess", null)).StatusCode);
    }

    [Fact]
    public async Task ImageThatBecomesReady_AppearsInTheCachedPublicSlide()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        (await admin.PutAsJsonAsync($"/api/slides/{slide.Id}/publication", new { isPublished = true })).EnsureSuccessStatusCode();
        var anonymous = api.CreateClient();
        await anonymous.GetAsync($"/api/public/slides/{slide.Id}");

        await admin.PostAsync($"/api/slides/{slide.Id}/images", TestData.ImageForm(1));

        // Polling keeps filling the cache, so this only passes if the worker clears it.
        var published = await TestData.EventuallyAsync(async () =>
        {
            var current = await anonymous.GetFromJsonAsync<PublicSlideResponse>($"/api/public/slides/{slide.Id}");
            return current!.Images.Count > 0 ? current : null;
        });
        Assert.Single(published.Images);
    }

    [Theory]
    [InlineData("image")]
    [InlineData("slide")]
    [InlineData("box")]
    [InlineData("group")]
    public async Task Deleting_AtAnyLevel_RemovesEveryFile(string level)
    {
        // Arrange
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        var box = await admin.GetFromJsonAsync<BoxResponse>($"/api/boxes/{slide.BoxId}");
        var name = Guid.NewGuid().ToString("N");
        var image = await TestData.UploadAndProcessAsync(admin, slide.Id, TestData.ImageForm(1, $"{name}.png"));
        Assert.Equal(4, await api.CountStoredFilesAsync(name)); // original, thumbnail, .dzi and one tile

        // Act
        var delete = await admin.DeleteAsync(level switch
        {
            "image" => $"/api/images/{image.Id}",
            "slide" => $"/api/slides/{slide.Id}",
            "box" => $"/api/boxes/{slide.BoxId}",
            _ => $"/api/groups/{box!.GroupId}",
        });

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        await TestData.EventuallyAsync(async () => await api.CountStoredFilesAsync(name) == 0 ? "clean" : null);
    }
}
