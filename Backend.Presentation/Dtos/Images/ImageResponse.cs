namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Images;

/// <summary>
/// Response body representing an image associated with a slide. Its URLs need a media token unless the
/// slide is published. ThumbnailUrl, Width and Height are null until Status is "Ready".
/// </summary>
public record ImageResponse(int Id, string FileUrl, string FileName, int Order, DateTime UploadedAt, int SlideId,
    int? Objective, decimal? MicronsPerPixel, string Status, string? ProcessingError,
    string? ThumbnailUrl, int? Width, int? Height);
