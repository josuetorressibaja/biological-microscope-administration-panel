namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

// Mirror the API's JSON contracts. Kept separate from the server DTOs on purpose,
// so a breaking change to the wire format makes these tests fail.
public record LoginRequest(string Email, string Password);
public record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, string Email, List<string> Roles);
public record CurrentUserResponse(string Email, List<string> Roles);
public record GroupResponse(int Id, string Name);
public record BoxResponse(int Id, int Number, string Name, int GroupId);
public record SlideResponse(int Id, string Code, string Name, int BoxId, string? Description, string? Observations);
public record ImageResponse(int Id, string FileUrl, string FileName, int Order, DateTime UploadedAt, int SlideId);
public record SlideDetailResponse(int Id, string Code, string Name, int BoxId, string? Description, string? Observations, List<ImageResponse> Images);
public record PagedSlidesResponse(List<SlideResponse> Items, int TotalCount, int Page, int PageSize);
