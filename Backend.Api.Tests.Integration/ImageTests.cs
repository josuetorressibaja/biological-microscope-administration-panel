using System.Net;
using System.Net.Http.Json;
using UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration;

/// <summary>Image upload, static serving, reordering and deletion, including the file on disk.</summary>
[Collection(ApiCollection.Name)]
public class ImageTests(ApiFactory api)
{
    [Fact]
    public async Task UploadImage_ThenItIsListedAndServed()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);

        var image = await (await admin.PostAsync($"/api/slides/{slide.Id}/images", TestData.ImageForm(1))).ReadAsync<ImageResponse>();
        var detail = await admin.GetFromJsonAsync<SlideDetailResponse>($"/api/slides/{slide.Id}");
        var file = await api.CreateClient().GetAsync(image.FileUrl);

        Assert.Equal([image.Id], detail!.Images.Select(i => i.Id));
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("image/png", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal(TestData.TinyPng(), await file.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task UpdateImageOrder_ChangesOrder()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        var image = await (await admin.PostAsync($"/api/slides/{slide.Id}/images", TestData.ImageForm(1))).ReadAsync<ImageResponse>();

        var updated = await (await admin.PutAsJsonAsync($"/api/images/{image.Id}", new { order = 4 })).ReadAsync<ImageResponse>();

        Assert.Equal(4, updated.Order);
    }

    [Fact]
    public async Task DeleteImage_RemovesRecordAndFile()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        var image = await (await admin.PostAsync($"/api/slides/{slide.Id}/images", TestData.ImageForm(1))).ReadAsync<ImageResponse>();

        var delete = await admin.DeleteAsync($"/api/images/{image.Id}");
        var detail = await admin.GetFromJsonAsync<SlideDetailResponse>($"/api/slides/{slide.Id}");
        var file = await api.CreateClient().GetAsync(image.FileUrl);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Empty(detail!.Images);
        Assert.Equal(HttpStatusCode.NotFound, file.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public async Task UploadImage_OrderOutOfRange_Returns400(int order)
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);

        var response = await admin.PostAsync($"/api/slides/{slide.Id}/images", TestData.ImageForm(order));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UploadImage_UnknownSlide_Returns404()
    {
        var response = await api.AdminClient().PostAsync($"/api/slides/{int.MaxValue}/images", TestData.ImageForm(1));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
