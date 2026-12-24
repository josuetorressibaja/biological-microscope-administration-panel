namespace UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

/// <summary>Where an <see cref="Image"/> is in the processing pipeline.</summary>
public enum ImageStatus
{
    /// <summary>Uploaded; its thumbnail and tiles are pending or being generated.</summary>
    Processing,

    /// <summary>Thumbnail and tiles are available.</summary>
    Ready,

    /// <summary>Processing stopped; see <see cref="Image.ProcessingError"/>. It can be retried.</summary>
    Failed,
}

/// <summary>Why processing an <see cref="Image"/> failed.</summary>
public enum ImageProcessingError
{
    /// <summary>The file is damaged or not in a supported image format.</summary>
    InvalidImage,

    /// <summary>The image has more pixels than the pipeline accepts.</summary>
    TooLarge,

    /// <summary>The original file is no longer in storage.</summary>
    FileMissing,

    /// <summary>Every attempt failed or was interrupted.</summary>
    Unexpected,
}
