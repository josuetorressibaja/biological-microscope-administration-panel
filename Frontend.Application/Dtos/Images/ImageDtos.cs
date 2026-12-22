namespace UCR.EB.BioMicroscopeAdmin.Frontend.Application.Dtos.Images;

public record ImageDto(int Id, string FileUrl, string FileName, int Order, DateTime UploadedAt, int SlideId, int? Objective, decimal? MicronsPerPixel)
{
    /// <summary>Magnifications accepted by the backend.</summary>
    public static readonly int[] Objectives = [4, 10, 40, 100];
}
public record UpdateImageOrderDto(int Order);
public record UpdateImageCalibrationDto(int? Objective, decimal? MicronsPerPixel);
