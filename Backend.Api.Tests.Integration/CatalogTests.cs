using System.Net;
using System.Net.Http.Json;
using UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration;

/// <summary>Groups, boxes and slides end to end, on a real PostgreSQL database.</summary>
[Collection(ApiCollection.Name)]
public class CatalogTests(ApiFactory api)
{
    [Fact]
    public async Task CreateGroupBoxAndSlide_ThenReadThemBack()
    {
        var admin = api.AdminClient();

        var group = await TestData.CreateGroupAsync(admin);
        var box = await TestData.CreateBoxAsync(admin, group.Id);
        var slide = await TestData.CreateSlideAsync(admin, box.Id);

        var boxesInGroup = await admin.GetFromJsonAsync<List<BoxResponse>>($"/api/groups/{group.Id}/boxes");
        var slidesInBox = await admin.GetFromJsonAsync<List<SlideResponse>>($"/api/boxes/{box.Id}/slides");
        var detail = await admin.GetFromJsonAsync<SlideDetailResponse>($"/api/slides/{slide.Id}");

        Assert.Equal([box.Id], boxesInGroup!.Select(b => b.Id));
        Assert.Equal([slide.Id], slidesInBox!.Select(s => s.Id));
        Assert.Equal(slide.Code, detail!.Code);
        Assert.Equal(box.Id, detail.BoxId);
    }

    [Fact]
    public async Task SearchSlides_ByName_FindsOnlyMatches()
    {
        var admin = api.AdminClient();
        var group = await TestData.CreateGroupAsync(admin);
        var box = await TestData.CreateBoxAsync(admin, group.Id);
        var target = await TestData.CreateSlideAsync(admin, box.Id, name: TestData.Unique("Volvox"));
        await TestData.CreateSlideAsync(admin, box.Id);

        var page = await admin.GetFromJsonAsync<PagedSlidesResponse>(
            $"/api/slides?search={Uri.EscapeDataString(target.Name)}&page=1&pageSize=10");

        Assert.Equal(1, page!.TotalCount);
        Assert.Equal(target.Id, page.Items.Single().Id);
    }

    [Fact]
    public async Task ListSlides_FilteredByBox_PaginatesWithTotalCount()
    {
        var admin = api.AdminClient();
        var group = await TestData.CreateGroupAsync(admin);
        var box = await TestData.CreateBoxAsync(admin, group.Id);
        for (var i = 0; i < 3; i++) await TestData.CreateSlideAsync(admin, box.Id);

        var page2 = await admin.GetFromJsonAsync<PagedSlidesResponse>($"/api/slides?boxId={box.Id}&page=2&pageSize=2");

        Assert.Equal(3, page2!.TotalCount);
        Assert.Single(page2.Items);
    }

    [Fact]
    public async Task ListSlides_InvalidPageSize_Returns400()
    {
        var response = await api.AdminClient().GetAsync("/api/slides?page=1&pageSize=1000");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateSlide_ChangesDescriptionAndObservations()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);

        var response = await admin.PutAsJsonAsync($"/api/slides/{slide.Id}",
            new { description = "Nueva descripción", observations = "Vista a 400x" });
        var detail = await admin.GetFromJsonAsync<SlideDetailResponse>($"/api/slides/{slide.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Nueva descripción", detail!.Description);
        Assert.Equal("Vista a 400x", detail.Observations);
    }

    [Fact]
    public async Task DeleteGroup_CascadesToBoxesAndSlides()
    {
        var admin = api.AdminClient();
        var slide = await TestData.CreateSlideWithParentsAsync(admin);
        var box = await admin.GetFromJsonAsync<BoxResponse>($"/api/boxes/{slide.BoxId}");

        var delete = await admin.DeleteAsync($"/api/groups/{box!.GroupId}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/boxes/{box.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/slides/{slide.Id}")).StatusCode);
    }

    [Fact]
    public async Task CreateSlide_UnknownBox_ReturnsClientError()
    {
        var response = await api.AdminClient().PostAsJsonAsync("/api/slides",
            new { code = TestData.Unique("S"), name = "Huérfana", boxId = int.MaxValue });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateBox_UnknownGroup_ReturnsClientError()
    {
        var response = await api.AdminClient().PostAsJsonAsync("/api/boxes",
            new { number = 1, name = "Huérfana", groupId = int.MaxValue });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetSlide_Unknown_Returns404()
    {
        var response = await api.AdminClient().GetAsync($"/api/slides/{int.MaxValue}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UnknownApiRoute_Returns404()
    {
        var response = await api.AdminClient().GetAsync("/api/does-not-exist");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
