using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration;

/// <summary>The public site as the server renders it, and how it shares the host with the API and the panel.</summary>
[Collection(ApiCollection.Name)]
public class MicroscopeSiteTests(ApiFactory api)
{
    private async Task<SlideResponse> PublishedSlideAsync()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        (await admin.PutAsJsonAsync($"/api/slides/{slide.Id}/publication", new { isPublished = true })).EnsureSuccessStatusCode();
        return slide;
    }

    [Fact]
    public async Task Catalog_ListsPublishedSlidesOnly()
    {
        var published = await PublishedSlideAsync();
        var draft = await TestData.CreateSlideWithParentsAsync(api.AdminClient());

        var html = await api.CreateClient().GetStringAsync("/");

        Assert.Contains(published.Name, html);
        Assert.DoesNotContain(draft.Name, html);
    }

    [Fact]
    public async Task Catalog_CanBeSearchedWithoutJavaScript()
    {
        var wanted = await PublishedSlideAsync();
        var other = await PublishedSlideAsync();
        var client = api.CreateClient();

        var found = await client.GetStringAsync($"/?q={wanted.Code}&grupo=&tincion=");
        var nothing = await client.GetAsync("/?q=nada-coincide&grupo=abc");

        Assert.Contains(wanted.Name, found);
        Assert.DoesNotContain(other.Name, found);
        Assert.Equal(HttpStatusCode.OK, nothing.StatusCode);
        Assert.Contains("Ninguna lámina coincide", WebUtility.HtmlDecode(await nothing.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task SlidePage_WithImages_IncludesTheViewer()
    {
        var slide = await PublishedSlideAsync();
        var client = api.CreateClient();
        var before = await client.GetStringAsync($"/laminas/{slide.Id}");

        await TestData.UploadAndProcessAsync(api.AdminClient(), slide.Id, TestData.ImageForm(1, objective: "40"));
        var after = await client.GetStringAsync($"/laminas/{slide.Id}");

        Assert.Contains("no tiene imágenes", WebUtility.HtmlDecode(before));
        Assert.Contains("class=\"microscope\"", after);
        Assert.Contains("\"type\":\"webassembly\"", after);
    }

    [Fact]
    public async Task DraftAndUnknownSlides_AreTheSame404()
    {
        var draft = await TestData.CreateSlideWithParentsAsync(api.AdminClient());
        var client = api.CreateClient();

        var draftPage = await client.GetAsync($"/laminas/{draft.Id}");
        var unknownPage = await client.GetAsync($"/laminas/{int.MaxValue}");

        Assert.Equal(HttpStatusCode.NotFound, draftPage.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownPage.StatusCode);
        Assert.DoesNotContain(draft.Name, await draftPage.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UnknownAddresses_AreA404Page_ButNotUnderTheApi()
    {
        var client = api.CreateClient();

        var page = await client.GetAsync("/no-existe");
        var apiRoute = await client.GetAsync("/api/no-existe");

        Assert.Equal((HttpStatusCode.NotFound, "text/html"), (page.StatusCode, page.Content.Headers.ContentType?.MediaType));
        Assert.Equal(HttpStatusCode.NotFound, apiRoute.StatusCode);
        Assert.Null(apiRoute.Content.Headers.ContentType);
    }

    [Fact]
    public async Task PanelAddress_WithoutTrailingSlash_IsRedirected()
    {
        var client = api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/admin");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/admin/", response.Headers.Location?.ToString());
    }
}
