namespace UCR.EB.BioMicroscopeAdmin.Backend.Api.Tests.Integration.Infrastructure;

// Mirror the API's JSON contracts. Kept separate from the server DTOs on purpose,
// so a breaking change to the wire format makes these tests fail.
public record LoginRequest(string Email, string Password);
public record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, string Email, List<string> Roles);
public record CurrentUserResponse(string Email, List<string> Roles);
public record GroupResponse(int Id, string Name);
public record BoxResponse(int Id, int Number, string Name, int GroupId);
public record SlideResponse(int Id, string Code, string Name, int BoxId, string? Description, string? Observations, string? Stain, bool IsPublished);
public record ImageResponse(int Id, string FileUrl, string FileName, int Order, DateTime UploadedAt, int SlideId, int? Objective, decimal? MicronsPerPixel,
    string Status, string? ProcessingError, string? ThumbnailUrl, int? Width, int? Height);
public record MediaTokenResponse(string Token, DateTime ExpiresAtUtc);
public record SlideDetailResponse(int Id, string Code, string Name, int BoxId, string? Description, string? Observations, List<ImageResponse> Images, string? Stain, bool IsPublished);
public record PagedSlidesResponse(List<SlideResponse> Items, int TotalCount, int Page, int PageSize);
public record PublicCollectionResponse(List<PublicGroupResponse> Groups);
public record PublicGroupResponse(int Id, string Name, List<PublicBoxResponse> Boxes);
public record PublicBoxResponse(int Id, int Number, string Name, List<PublicSlideSummaryResponse> Slides);
public record PublicSlideSummaryResponse(int Id, string Code, string Name, string? Stain, string? CoverUrl, List<int> Objectives);
public record PublicSlideResponse(int Id, string Code, string Name, string? Description, string? Observations, string? Stain, string GroupName, string BoxName, List<PublicImageResponse> Images);
public record PublicImageResponse(int Id, string TilesUrl, string ThumbnailUrl, int Width, int Height, int? Objective, decimal? MicronsPerPixel,
    List<AnnotationResponse> Annotations);

public record AnnotationResponse(int Id, string Label, string? Description, double X, double Y, double Radius);

public record StartClassResponse(string Code, string HostKey);
public record ClassView(int SlideId, int? ImageId, double X, double Y, double Zoom, string? Structure, bool ShowNames);
public record ClassState(long Version, ClassView View, bool HostIsPresent, int Students, bool HasEnded);

public record UsageReport(List<DailyOpenings> Daily, List<ObjectiveUse> Objectives, List<SlideUse> Slides);
public record DailyOpenings(DateOnly Date, int Openings);
public record ObjectiveUse(int Objective, int ImagesOpened);
public record SlideUse(int Id, string Code, string Name, bool IsPublished, int Openings, int LiveClasses);
