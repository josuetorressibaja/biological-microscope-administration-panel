namespace UCR.EB.BioMicroscopeAdmin.Frontend.Infrastructure.ApiClient;

// These mirror the backend's Presentation DTOs exactly.
internal record GroupResponse(int Id, string Name);
internal record BoxResponse(int Id, int Number, string Name, int GroupId);
internal record SlideResponse(int Id, string Code, string Name, int BoxId, string? Description, string? Observations, string? Stain, bool IsPublished);
internal record SlideDetailResponse(int Id, string Code, string Name, int BoxId, string? Description, string? Observations, List<ImageResponse> Images, string? Stain, bool IsPublished);
internal record PagedSlidesResponse(List<SlideResponse> Items, int TotalCount, int Page, int PageSize);
internal record ImageResponse(int Id, string FileUrl, string FileName, int Order, DateTime UploadedAt, int SlideId, int? Objective, decimal? MicronsPerPixel,
    string Status, string? ProcessingError, string? ThumbnailUrl, int? Width, int? Height);
internal record AnnotationBody(string Label, string? Description, double X, double Y, double Radius);
internal record MediaTokenResponse(string Token, DateTime ExpiresAtUtc);

// Request bodies sent to the backend.
internal record CreateGroupRequest(string Name);
internal record CreateBoxRequest(int Number, string Name, int GroupId);
internal record UpdateBoxRequest(int Number, string Name);
internal record CreateSlideRequest(string Code, string Name, int BoxId, string? Description, string? Observations, string? Stain);
internal record UpdateSlideRequest(string? Description, string? Observations, string? Stain);
internal record UpdateSlidePublicationRequest(bool IsPublished);
internal record UpdateImageOrderRequest(int Order);
internal record UpdateImageCalibrationRequest(int? Objective, decimal? MicronsPerPixel);
internal record ReplaceAnnotationsRequest(List<AnnotationBody> Annotations);

// Authentication.
internal record LoginRequest(string Email, string Password);
internal record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, string Email, List<string> Roles);
internal record AuthOptionsResponse(bool DemoLoginEnabled);
internal record StartClassRequest(int SlideId);
internal record StartClassResponse(string Code, string HostKey);
internal record UsageResponse(List<DailyOpeningsResponse> Daily, List<ObjectiveUseResponse> Objectives, List<SlideUseResponse> Slides);
internal record DailyOpeningsResponse(DateOnly Date, int Openings);
internal record ObjectiveUseResponse(int Objective, int ImagesOpened);
internal record SlideUseResponse(int Id, string Code, string Name, bool IsPublished, int Openings, int LiveClasses);
