using System.Globalization;
using System.Net.Http.Json;

namespace UCR.EB.BioMicroscopeAdmin.Frontend.Infrastructure.ApiClient;

/// <summary>
/// Typed HTTP client that wraps <see cref="HttpClient"/> using System.Net.Http.Json.
/// Follows the Kiota-style request-adapter pattern; can be replaced by a generated
/// client (see kiota-config.json) once the backend exposes its OpenAPI document.
/// </summary>
internal sealed class BioMicroscopeApiClient(HttpClient http)
{
    private static async Task<T> ReadCreatedAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<T>();
        return result ?? throw new InvalidOperationException("Empty response body from API.");
    }

    // Auth: wrong credentials or a missing demo account come back as null, not as an exception.
    public async Task<LoginResponse?> LoginAsync(LoginRequest body) =>
        await ReadLoginAsync(await http.PostAsJsonAsync("api/auth/login", body));

    public async Task<LoginResponse?> DemoLoginAsync() =>
        await ReadLoginAsync(await http.PostAsync("api/auth/demo-login", null));

    public Task<AuthOptionsResponse?> GetAuthOptionsAsync() =>
        http.GetFromJsonAsync<AuthOptionsResponse>("api/auth/options");

    private static async Task<LoginResponse?> ReadLoginAsync(HttpResponseMessage response)
    {
        if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<LoginResponse>();
    }

    // Groups
    public Task<List<GroupResponse>?> GetGroupsAsync() =>
        http.GetFromJsonAsync<List<GroupResponse>>("api/groups");

    public Task<GroupResponse?> GetGroupAsync(int id) =>
        http.GetFromJsonAsync<GroupResponse>($"api/groups/{id}");

    public async Task<GroupResponse> CreateGroupAsync(CreateGroupRequest body) =>
        await ReadCreatedAsync<GroupResponse>(await http.PostAsJsonAsync("api/groups", body));

    public async Task<GroupResponse> UpdateGroupAsync(int id, CreateGroupRequest body) =>
        await ReadCreatedAsync<GroupResponse>(await http.PutAsJsonAsync($"api/groups/{id}", body));

    public async Task DeleteGroupAsync(int id) =>
        (await http.DeleteAsync($"api/groups/{id}")).EnsureSuccessStatusCode();

    // Boxes
    public Task<List<BoxResponse>?> GetBoxesAsync() =>
        http.GetFromJsonAsync<List<BoxResponse>>("api/boxes");

    public Task<BoxResponse?> GetBoxAsync(int id) =>
        http.GetFromJsonAsync<BoxResponse>($"api/boxes/{id}");

    public Task<List<BoxResponse>?> GetBoxesByGroupAsync(int groupId) =>
        http.GetFromJsonAsync<List<BoxResponse>>($"api/groups/{groupId}/boxes");

    public async Task<BoxResponse> CreateBoxAsync(CreateBoxRequest body) =>
        await ReadCreatedAsync<BoxResponse>(await http.PostAsJsonAsync("api/boxes", body));

    public async Task<BoxResponse> UpdateBoxAsync(int id, UpdateBoxRequest body) =>
        await ReadCreatedAsync<BoxResponse>(await http.PutAsJsonAsync($"api/boxes/{id}", body));

    public async Task DeleteBoxAsync(int id) =>
        (await http.DeleteAsync($"api/boxes/{id}")).EnsureSuccessStatusCode();

    // Slides
    public Task<PagedSlidesResponse?> GetSlidesAsync(string? search, int? boxId, int page, int pageSize)
    {
        var query = new List<string> { $"page={page}", $"pageSize={pageSize}" };
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");
        if (boxId is not null) query.Add($"boxId={boxId}");
        return http.GetFromJsonAsync<PagedSlidesResponse>($"api/slides?{string.Join('&', query)}");
    }

    public Task<SlideDetailResponse?> GetSlideAsync(int id) =>
        http.GetFromJsonAsync<SlideDetailResponse>($"api/slides/{id}");

    public Task<List<SlideResponse>?> GetSlidesByBoxAsync(int boxId) =>
        http.GetFromJsonAsync<List<SlideResponse>>($"api/boxes/{boxId}/slides");

    public async Task<SlideResponse> CreateSlideAsync(CreateSlideRequest body) =>
        await ReadCreatedAsync<SlideResponse>(await http.PostAsJsonAsync("api/slides", body));

    public async Task<SlideResponse> UpdateSlideAsync(int id, UpdateSlideRequest body) =>
        await ReadCreatedAsync<SlideResponse>(await http.PutAsJsonAsync($"api/slides/{id}", body));

    public async Task<SlideResponse> UpdateSlidePublicationAsync(int id, UpdateSlidePublicationRequest body) =>
        await ReadCreatedAsync<SlideResponse>(await http.PutAsJsonAsync($"api/slides/{id}/publication", body));

    public async Task DeleteSlideAsync(int id) =>
        (await http.DeleteAsync($"api/slides/{id}")).EnsureSuccessStatusCode();

    // Usage
    public Task<UsageResponse?> GetUsageAsync(int days) =>
        http.GetFromJsonAsync<UsageResponse>($"api/usage?days={days}");

    // Live classes
    public async Task<StartClassResponse> StartClassAsync(StartClassRequest body) =>
        await ReadCreatedAsync<StartClassResponse>(await http.PostAsJsonAsync("api/classes", body));

    // Images
    public Task<List<ImageResponse>?> GetImagesAsync(int slideId) =>
        http.GetFromJsonAsync<List<ImageResponse>>($"api/slides/{slideId}/images");

    public async Task<ImageResponse> UploadImageAsync(int slideId, Stream fileStream, string fileName, int order,
        int? objective, decimal? micronsPerPixel)
    {
        using var content = new MultipartFormDataContent();
        var fileContent = new StreamContent(fileStream);
        content.Add(fileContent, "file", fileName);
        content.Add(new StringContent(order.ToString()), "order");
        if (objective is not null)
            content.Add(new StringContent(objective.Value.ToString(CultureInfo.InvariantCulture)), "objective");
        if (micronsPerPixel is not null)
            content.Add(new StringContent(micronsPerPixel.Value.ToString(CultureInfo.InvariantCulture)), "micronsPerPixel");
        return await ReadCreatedAsync<ImageResponse>(
            await http.PostAsync($"api/slides/{slideId}/images", content));
    }

    public async Task<ImageResponse> UpdateImageOrderAsync(int id, UpdateImageOrderRequest body) =>
        await ReadCreatedAsync<ImageResponse>(await http.PutAsJsonAsync($"api/images/{id}", body));

    public async Task<ImageResponse> UpdateImageCalibrationAsync(int id, UpdateImageCalibrationRequest body) =>
        await ReadCreatedAsync<ImageResponse>(await http.PutAsJsonAsync($"api/images/{id}/calibration", body));

    public Task<List<AnnotationBody>?> GetAnnotationsAsync(int imageId) =>
        http.GetFromJsonAsync<List<AnnotationBody>>($"api/images/{imageId}/annotations");

    public async Task ReplaceAnnotationsAsync(int imageId, ReplaceAnnotationsRequest body) =>
        (await http.PutAsJsonAsync($"api/images/{imageId}/annotations", body)).EnsureSuccessStatusCode();

    public async Task ReprocessImageAsync(int id) =>
        (await http.PostAsync($"api/images/{id}/reprocess", null)).EnsureSuccessStatusCode();

    public async Task<MediaTokenResponse> CreateMediaTokenAsync() =>
        await ReadCreatedAsync<MediaTokenResponse>(await http.PostAsync("api/media-token", null));

    public async Task DeleteImageAsync(int id) =>
        (await http.DeleteAsync($"api/images/{id}")).EnsureSuccessStatusCode();
}
