namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Images;

/// <summary>Request body for setting an image's objective and calibration. Null clears the value.</summary>
public record UpdateImageCalibrationRequest(int? Objective, decimal? MicronsPerPixel);
