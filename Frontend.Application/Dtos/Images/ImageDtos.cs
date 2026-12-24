namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Images;

public record ImageDto(int Id, string FileUrl, string FileName, int Order, DateTime UploadedAt, int SlideId, int? Objective, decimal? MicronsPerPixel,
    string Status, string? ProcessingError, string? ThumbnailUrl, int? Width, int? Height)
{
    public bool IsReady => Status == "Ready";
    public bool IsProcessing => Status == "Processing";
    public bool HasFailed => Status == "Failed";

    /// <summary>Magnifications accepted by the backend.</summary>
    public static readonly int[] Objectives = [4, 10, 40, 100];
}
public record UpdateImageOrderDto(int Order);
public record UpdateImageCalibrationDto(int? Objective, decimal? MicronsPerPixel);
