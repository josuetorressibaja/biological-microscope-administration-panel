using System.Net;
using System.Net.Http.Json;
using UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration;

/// <summary>The anonymous API behind the virtual microscope: what it exposes, what it hides, and its cache.</summary>
[Collection(ApiCollection.Name)]
public class PublicApiTests(ApiFactory api)
{
    private static async Task PublishAsync(HttpClient admin, int slideId, bool isPublished = true) =>
        (await admin.PutAsJsonAsync($"/api/slides/{slideId}/publication", new { isPublished })).EnsureSuccessStatusCode();

    private static async Task<List<PublicSlideSummaryResponse>> ListSlidesAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<PublicCollectionResponse>("/api/public/collection"))!
            .Groups.SelectMany(g => g.Boxes).SelectMany(b => b.Slides).ToList();

    [Fact]
    public async Task NewSlide_IsADraft_AndNotVisibleAnonymously()
    {
        var slide = await TestData.CreateSlideWithParentsAsync(api.AdminClient());
        var anonymous = api.CreateClient();

        var detail = await anonymous.GetAsync($"/api/public/slides/{slide.Id}");

        Assert.False(slide.IsPublished);
        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        Assert.DoesNotContain(await ListSlidesAsync(anonymous), s => s.Id == slide.Id);
    }

    [Fact]
    public async Task PublishedSlide_IsVisibleAnonymously_WithItsMicroscopyData()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        (await admin.PutAsJsonAsync($"/api/slides/{slide.Id}", new { description = "Desc", stain = "Gram" })).EnsureSuccessStatusCode();
        var image = await TestData.UploadAndProcessAsync(admin, slide.Id,
            TestData.ImageForm(1, objective: "40", micronsPerPixel: "0.25"));
        await PublishAsync(admin, slide.Id);
        var anonymous = api.CreateClient();

        var detail = await anonymous.GetFromJsonAsync<PublicSlideResponse>($"/api/public/slides/{slide.Id}");
        var summary = Assert.Single(await ListSlidesAsync(anonymous), s => s.Id == slide.Id);

        Assert.Equal("Gram", detail!.Stain);
        var shown = Assert.Single(detail.Images);
        Assert.Empty(shown.Annotations);
        Assert.Equal(new PublicImageResponse(
            image.Id, $"/media/{image.Id}/tiles.dzi", $"/media/{image.Id}/thumbnail.jpg", 1, 1, 40, 0.25m, shown.Annotations), shown);
        Assert.Equal([40], summary.Objectives);
        Assert.Equal(image.ThumbnailUrl, summary.CoverUrl);
    }

    [Fact]
    public async Task RepeatedRequest_IsServedFromTheCache()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        await PublishAsync(admin, slide.Id);
        var anonymous = api.CreateClient();

        await anonymous.GetAsync($"/api/public/slides/{slide.Id}");
        var second = await anonymous.GetAsync($"/api/public/slides/{slide.Id}?ignored=1");

        Assert.NotNull(second.Headers.Age);
    }

    [Fact]
    public async Task Unpublishing_TakesEffectAtOnce_DespiteTheCache()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        await PublishAsync(admin, slide.Id);
        var anonymous = api.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync($"/api/public/slides/{slide.Id}")).StatusCode);
        Assert.Contains(await ListSlidesAsync(anonymous), s => s.Id == slide.Id);

        await PublishAsync(admin, slide.Id, isPublished: false);

        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"/api/public/slides/{slide.Id}")).StatusCode);
        Assert.DoesNotContain(await ListSlidesAsync(anonymous), s => s.Id == slide.Id);
    }

    [Fact]
    public async Task EditingAnImage_RefreshesTheCachedSlide()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        var image = await TestData.UploadAndProcessAsync(admin, slide.Id, TestData.ImageForm(1));
        await PublishAsync(admin, slide.Id);
        var anonymous = api.CreateClient();
        await anonymous.GetAsync($"/api/public/slides/{slide.Id}");

        (await admin.PutAsJsonAsync($"/api/images/{image.Id}/calibration", new { objective = 100, micronsPerPixel = 0.1 })).EnsureSuccessStatusCode();
        var detail = await anonymous.GetFromJsonAsync<PublicSlideResponse>($"/api/public/slides/{slide.Id}");

        Assert.Equal(100, detail!.Images.Single().Objective);
    }

    [Fact]
    public async Task EditingASlide_KeepsItPublished()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        await PublishAsync(admin, slide.Id);

        var updated = await (await admin.PutAsJsonAsync($"/api/slides/{slide.Id}", new { description = "New" })).ReadAsync<SlideResponse>();

        Assert.True(updated.IsPublished);
    }

    [Theory]
    [InlineData("25", null)]
    [InlineData(null, "0")]
    public async Task UploadImage_InvalidCalibration_Returns400(string? objective, string? micronsPerPixel)
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);

        var response = await admin.PostAsync($"/api/slides/{slide.Id}/images",
            TestData.ImageForm(1, objective: objective, micronsPerPixel: micronsPerPixel));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Viewer_CannotPublishOrCalibrate()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        var image = await (await admin.PostAsync($"/api/slides/{slide.Id}/images", TestData.ImageForm(1))).ReadAsync<ImageResponse>();
        var viewer = api.ViewerClient();

        var publish = await viewer.PutAsJsonAsync($"/api/slides/{slide.Id}/publication", new { isPublished = true });
        var calibrate = await viewer.PutAsJsonAsync($"/api/images/{image.Id}/calibration", new { objective = 40 });

        Assert.Equal(HttpStatusCode.Forbidden, publish.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, calibrate.StatusCode);
    }
}
