using System.Net;
using System.Net.Http.Json;
using UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration;

/// <summary>Image upload validation and reordering. What happens to the files is in ImagePipelineTests.</summary>
[Collection(ApiCollection.Name)]
public class ImageTests(ApiFactory api)
{
    [Fact]
    public async Task UpdateImageOrder_ChangesOrder()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        var image = await (await admin.PostAsync($"/api/slides/{slide.Id}/images", TestData.ImageForm(1))).ReadAsync<ImageResponse>();

        var updated = await (await admin.PutAsJsonAsync($"/api/images/{image.Id}", new { order = 4 })).ReadAsync<ImageResponse>();

        Assert.Equal(4, updated.Order);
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
