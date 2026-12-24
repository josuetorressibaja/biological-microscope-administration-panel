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

    /// <summary>Uploads an image and waits until the background worker is done with it.</summary>
    public static async Task<ImageResponse> UploadAndProcessAsync(HttpClient admin, int slideId, MultipartFormDataContent form)
    {
        var uploaded = await (await admin.PostAsync($"/api/slides/{slideId}/images", form)).ReadAsync<ImageResponse>();
        return await WaitUntilProcessedAsync(admin, slideId, uploaded.Id);
    }

    public static Task<ImageResponse> WaitUntilProcessedAsync(HttpClient admin, int slideId, int imageId) =>
        EventuallyAsync(async () =>
            (await admin.GetFromJsonAsync<List<ImageResponse>>($"/api/slides/{slideId}/images"))!
                .SingleOrDefault(i => i.Id == imageId && i.Status != "Processing"));

    /// <summary>Repeats a check until it returns something, for work done in the background.</summary>
    public static async Task<T> EventuallyAsync<T>(Func<Task<T?>> check) where T : class
    {
        for (var attempt = 0; attempt < 150; attempt++)
        {
            if (await check() is { } result) return result;
            await Task.Delay(100);
        }
        throw new TimeoutException("The expected state was not reached in time.");
    }

    public static MultipartFormDataContent ImageForm(int order, string fileName = "cell.png",
        string? objective = null, string? micronsPerPixel = null, byte[]? content = null)
    {
        var file = new ByteArrayContent(content ?? TinyPng());
        file.Headers.ContentType = new("image/png");
        var form = new MultipartFormDataContent { { file, "file", fileName }, { new StringContent(order.ToString()), "order" } };
        if (objective is not null) form.Add(new StringContent(objective), "objective");
        if (micronsPerPixel is not null) form.Add(new StringContent(micronsPerPixel), "micronsPerPixel");
        return form;
    }
}
