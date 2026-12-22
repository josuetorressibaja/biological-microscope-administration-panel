using System.Net;
using System.Net.Http.Json;
using UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration;

/// <summary>From opening an image in the microscope to seeing it counted in the panel.</summary>
[Collection(ApiCollection.Name)]
public class UsageTests(ApiFactory api)
{
    private async Task<(SlideResponse Slide, ImageResponse Image)> SlideAsync(bool isPublished = true)
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        var image = await TestData.UploadAndProcessAsync(admin, slide.Id, TestData.ImageForm(1, objective: "40"));
        (await admin.PutAsJsonAsync($"/api/slides/{slide.Id}/publication", new { isPublished })).EnsureSuccessStatusCode();
        return (slide, image);
    }

    private Task<HttpResponseMessage> OpenAsync(int imageId, bool isFirst = true) =>
        api.CreateClient().PostAsJsonAsync("/api/public/usage", new { imageId, isFirst });

    private async Task<UsageReport> ReportAsync() =>
        await (await api.ViewerClient().GetAsync("/api/usage?days=7")).ReadAsync<UsageReport>();

    [Fact]
    public async Task ManyPeopleOpeningTheSameImageAtOnce_AreAllCounted()
    {
        var (slide, image) = await SlideAsync();
        var before = await ReportAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => OpenAsync(image.Id)));
        await OpenAsync(image.Id, isFirst: false);

        var after = await ReportAsync();
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Equal(20, after.Slides.Single(s => s.Id == slide.Id).Openings);
        Assert.Equal(7, after.Daily.Count);
        Assert.Equal(21, after.Objectives.Single(o => o.Objective == 40).ImagesOpened - before.Objectives.Single(o => o.Objective == 40).ImagesOpened);
    }

    [Fact]
    public async Task ImagesThatAreNotPublic_AreNotCounted()
    {
        var (slide, image) = await SlideAsync(isPublished: false);

        Assert.Equal(HttpStatusCode.NotFound, (await OpenAsync(image.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await OpenAsync(int.MaxValue)).StatusCode);
        Assert.DoesNotContain((await ReportAsync()).Slides, s => s.Id == slide.Id);
    }

    [Fact]
    public async Task StartedClasses_AreCounted()
    {
        var (slide, _) = await SlideAsync();

        (await api.ViewerClient().PostAsJsonAsync("/api/classes", new { slideId = slide.Id })).EnsureSuccessStatusCode();

        Assert.Equal((0, 1), (await ReportAsync()).Slides.Where(s => s.Id == slide.Id).Select(s => (s.Openings, s.LiveClasses)).Single());
    }

    [Fact]
    public async Task DeletingAUsedSlide_DeletesItsCounts()
    {
        var (slide, image) = await SlideAsync();
        await OpenAsync(image.Id);

        (await api.AdminClient().DeleteAsync($"/api/slides/{slide.Id}")).EnsureSuccessStatusCode();

        Assert.DoesNotContain((await ReportAsync()).Slides, s => s.Id == slide.Id);
    }

    [Fact]
    public async Task Report_NeedsASession_AndAReasonablePeriod()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.CreateClient().GetAsync("/api/usage")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.ViewerClient().GetAsync("/api/usage?days=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.ViewerClient().GetAsync("/api/usage?days=366")).StatusCode);
    }

    [Fact]
    public async Task AboutPage_IsPublic()
    {
        var html = await api.CreateClient().GetStringAsync("/acerca");
        Assert.Contains("href=\"swagger\"", html);
    }
}
