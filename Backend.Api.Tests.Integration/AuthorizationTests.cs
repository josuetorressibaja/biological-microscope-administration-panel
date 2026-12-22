using System.Net;
using System.Net.Http.Json;
using UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration;

/// <summary>A viewer can read everything but every write is refused with 403, before any data changes.</summary>
[Collection(ApiCollection.Name)]
public class AuthorizationTests(ApiFactory api)
{
    public static TheoryData<string, string> WriteEndpoints => new()
    {
        { "POST", "/api/groups" },
        { "PUT", "/api/groups/{group}" },
        { "DELETE", "/api/groups/{group}" },
        { "POST", "/api/boxes" },
        { "PUT", "/api/boxes/{box}" },
        { "DELETE", "/api/boxes/{box}" },
        { "POST", "/api/slides" },
        { "PUT", "/api/slides/{slide}" },
        { "DELETE", "/api/slides/{slide}" },
        { "POST", "/api/slides/{slide}/images" },
        { "POST", "/api/images/1/reprocess" },
        { "PUT", "/api/images/1/annotations" },
    };

    [Theory]
    [MemberData(nameof(WriteEndpoints))]
    public async Task Viewer_WriteEndpoint_Returns403AndChangesNothing(string method, string template)
    {
        // Arrange
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        var box = await admin.GetFromJsonAsync<BoxResponse>($"/api/boxes/{slide.BoxId}");
        var url = template.Replace("{group}", box!.GroupId.ToString())
            .Replace("{box}", box.Id.ToString())
            .Replace("{slide}", slide.Id.ToString());
        var request = new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = url.EndsWith("/images") ? TestData.ImageForm(1) : JsonContent.Create(new { name = "x" }),
        };

        // Act
        var response = await api.ViewerClient().SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var after = await admin.GetFromJsonAsync<SlideDetailResponse>($"/api/slides/{slide.Id}");
        Assert.Equal(slide.Name, after!.Name);
        Assert.Empty(after.Images);
    }

    [Theory]
    [InlineData("/api/groups")]
    [InlineData("/api/boxes")]
    [InlineData("/api/slides?page=1&pageSize=5")]
    public async Task Viewer_ReadEndpoint_ReturnsOk(string url)
    {
        var response = await api.ViewerClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
