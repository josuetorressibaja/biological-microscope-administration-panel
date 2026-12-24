namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.Slides;

/// <summary>Request body for publishing a slide to the virtual microscope, or taking it down.</summary>
public record UpdateSlidePublicationRequest(bool IsPublished);
