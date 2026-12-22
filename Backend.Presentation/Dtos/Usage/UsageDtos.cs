namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Usage;

/// <summary>Sent by the microscope when it opens an image.</summary>
/// <param name="IsFirst">Whether it is the first image seen of its slide.</param>
public record ImageOpenedRequest(int ImageId, bool IsFirst);
