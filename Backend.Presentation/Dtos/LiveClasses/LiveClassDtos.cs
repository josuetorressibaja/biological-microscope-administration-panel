namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Dtos.LiveClasses;

/// <summary>Request body for starting a class on a published slide.</summary>
public record StartClassRequest(int SlideId);

/// <summary>A class just started. Share the code with the students; the key lets its bearer lead the class.</summary>
public record StartClassResponse(string Code, string HostKey);
