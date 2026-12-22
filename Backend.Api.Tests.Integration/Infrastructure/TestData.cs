using System.Net.Http.Json;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

/// <summary>Creates catalog data through the API with unique names, so tests don't depend on each other.</summary>
public static class TestData
{
    private static int _counter;

    public static string Unique(string prefix) => $"{prefix}-{Interlocked.Increment(ref _counter)}-{Guid.NewGuid():N}"[..20];

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public static async Task<GroupResponse> CreateGroupAsync(HttpClient admin) =>
        await (await admin.PostAsJsonAsync("/api/groups", new { name = Unique("group") })).ReadAsync<GroupResponse>();

    public static async Task<BoxResponse> CreateBoxAsync(HttpClient admin, int groupId) =>
        await (await admin.PostAsJsonAsync("/api/boxes",
            new { number = Random.Shared.Next(1, 100_000), name = Unique("box"), groupId })).ReadAsync<BoxResponse>();

    public static async Task<SlideResponse> CreateSlideAsync(HttpClient admin, int boxId, string? name = null) =>
        await (await admin.PostAsJsonAsync("/api/slides",
            new { code = Unique("S"), name = name ?? Unique("slide"), boxId, description = "Desc", observations = (string?)null }))
            .ReadAsync<SlideResponse>();

    public static async Task<SlideResponse> CreateSlideWithParentsAsync(HttpClient admin)
    {
        var group = await CreateGroupAsync(admin);
        var box = await CreateBoxAsync(admin, group.Id);
        return await CreateSlideAsync(admin, box.Id);
    }

    /// <summary>A valid 1×1 PNG.</summary>
    public static byte[] TinyPng() => Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP4z8AAAAMBAQDJ/pLvAAAAAElFTkSuQmCC");

    public static MultipartFormDataContent ImageForm(int order, string fileName = "cell.png",
        string? objective = null, string? micronsPerPixel = null)
    {
        var file = new ByteArrayContent(TinyPng());
        file.Headers.ContentType = new("image/png");
        var form = new MultipartFormDataContent { { file, "file", fileName }, { new StringContent(order.ToString()), "order" } };
        if (objective is not null) form.Add(new StringContent(objective), "objective");
        if (micronsPerPixel is not null) form.Add(new StringContent(micronsPerPixel), "micronsPerPixel");
        return form;
    }
}
