using System.Net;
using System.Net.Http.Json;
using UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration;

/// <summary>Annotations of an image: from the panel to the virtual microscope.</summary>
[Collection(ApiCollection.Name)]
public class AnnotationTests(ApiFactory api)
{
    private static object Mark(string? label, double x = 0.5, double radius = 0.1, string? description = null) =>
        new { label, description, x, y = 0.5, radius };

    private static Task<HttpResponseMessage> SaveAsync(HttpClient client, int imageId, params object[] annotations) =>
        client.PutAsJsonAsync($"/api/images/{imageId}/annotations", new { annotations });

    private static Task<List<AnnotationResponse>?> ListAsync(HttpClient client, int imageId) =>
        client.GetFromJsonAsync<List<AnnotationResponse>>($"/api/images/{imageId}/annotations");

    private async Task<ImageResponse> ImageAsync()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        return await TestData.UploadAndProcessAsync(admin, slide.Id, TestData.ImageForm(1));
    }

    [Fact]
    public async Task Save_ReplacesThePreviousOnes_AndKeepsTheOrder()
    {
        var admin = api.AdminClient();
        var image = await ImageAsync();
        (await SaveAsync(admin, image.Id, Mark("Viejo"))).EnsureSuccessStatusCode();

        (await SaveAsync(admin, image.Id, Mark("  Pared "), Mark("Núcleo", 0.2, description: "Centro"), Mark("Pared", 0.9))).EnsureSuccessStatusCode();

        var saved = await ListAsync(api.ViewerClient(), image.Id);
        Assert.Equal(["Pared", "Núcleo", "Pared"], saved!.Select(a => a.Label));
        Assert.Equal((0.2, 0.5, 0.1, "Centro"), (saved[1].X, saved[1].Y, saved[1].Radius, saved[1].Description));
    }

    [Fact]
    public async Task Save_WithAnInvalidOne_ReportsIt_AndChangesNothing()
    {
        var admin = api.AdminClient();
        var image = await ImageAsync();
        (await SaveAsync(admin, image.Id, Mark("Núcleo"))).EnsureSuccessStatusCode();

        var response = await SaveAsync(admin, image.Id, Mark("Pared"), Mark(" "), Mark("Fuera", x: 1.5));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Annotations[1].Label", body);
        Assert.Contains("Annotations[2]", body);
        Assert.Equal("Núcleo", Assert.Single((await ListAsync(admin, image.Id))!).Label);
    }

    [Fact]
    public async Task Save_TooManyOrNone_Returns400()
    {
        var admin = api.AdminClient();
        var image = await ImageAsync();

        var tooMany = await SaveAsync(admin, image.Id, Enumerable.Repeat(Mark("A"), 41).ToArray());
        var missing = await admin.PutAsJsonAsync($"/api/images/{image.Id}/annotations", new { });

        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
    }

    [Fact]
    public async Task UnknownImage_Returns404()
    {
        var admin = api.AdminClient();
        Assert.Equal(HttpStatusCode.NotFound, (await SaveAsync(admin, int.MaxValue)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/images/{int.MaxValue}/annotations")).StatusCode);
    }

    [Fact]
    public async Task Anonymous_OnlySeesThemOnPublishedSlides_AndAtOnce()
    {
        var admin = api.AdminClient();
        var image = await ImageAsync();
        var anonymous = api.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/api/images/{image.Id}/annotations")).StatusCode);

        (await admin.PutAsJsonAsync($"/api/slides/{image.SlideId}/publication", new { isPublished = true })).EnsureSuccessStatusCode();
        await anonymous.GetAsync($"/api/public/slides/{image.SlideId}"); // now cached, without annotations
        (await SaveAsync(admin, image.Id, Mark("Heterocisto"))).EnsureSuccessStatusCode();

        var slide = await anonymous.GetFromJsonAsync<PublicSlideResponse>($"/api/public/slides/{image.SlideId}");
        Assert.Equal("Heterocisto", Assert.Single(slide!.Images.Single().Annotations).Label);
    }

    [Fact]
    public async Task DeletingTheSlide_DeletesItsAnnotations()
    {
        var admin = api.AdminClient();
        var image = await ImageAsync();
        (await SaveAsync(admin, image.Id, Mark("Núcleo"))).EnsureSuccessStatusCode();

        var response = await admin.DeleteAsync($"/api/slides/{image.SlideId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/images/{image.Id}/annotations")).StatusCode);
    }
}
