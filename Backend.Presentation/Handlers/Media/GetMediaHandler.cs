using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation.Handlers.Media;

/// <summary>
/// Handles GET /media/{id}/{file} — serves an image's original, thumbnail or tiles from storage.
/// The thumbnail and tiles of published slides are public. Anything else needs a media token, and
/// without one the answer is the same 404 as for an image that doesn't exist.
/// </summary>
public static partial class GetMediaHandler
{
    /// <summary>How long browsers and CDNs may keep showing an image after its slide is unpublished.</summary>
    private const string PublicCacheControl = "public, max-age=3600";
    private const string PrivateCacheControl = "private, max-age=3600";

    private static readonly FileExtensionContentTypeProvider ContentTypes = new();
    private static readonly HashSet<string> InlineTypes =
        ["image/jpeg", "image/png", "image/webp", "image/gif", "image/tiff", "image/bmp"];

    [GeneratedRegex(@"^(thumbnail\.jpg|tiles\.dzi|tiles_files/[0-9]{1,2}/[0-9]{1,6}_[0-9]{1,6}\.jpg)\z")]
    private static partial Regex DerivedFile();

    public static async Task<IResult> HandleAsync(
        [FromRoute] int id,
        [FromRoute] string? file,
        [FromQuery] string? token,
        HttpContext context,
        [FromServices] IImageService images,
        [FromServices] IFileStorageService storage,
        [FromServices] IMediaTokenService tokens)
    {
        // A proxy must not remember a 404: the slide may be published a moment later.
        context.Response.Headers.CacheControl = "no-store";

        var isOriginal = file == MediaRoutes.Original;
        if (file is null || (!isOriginal && !DerivedFile().IsMatch(file))) return Results.NotFound();

        var image = await images.FindByIdAsync(id);
        if (image is null || (!isOriginal && image.Status != ImageStatus.Ready)) return Results.NotFound();

        var isPublic = !isOriginal && image.Slide.IsPublished;
        if (!isPublic && !tokens.IsValid(token)) return Results.NotFound();

        var content = await storage.OpenAsync(image.FileUrl.Value, isOriginal ? null : file, context.RequestAborted);
        if (content is null) return Results.NotFound();

        context.Response.Headers.CacheControl = isPublic ? PublicCacheControl : PrivateCacheControl;
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return isOriginal ? ServeOriginal(content, image.FileName.Value) : Results.Stream(content, DerivedType(file));
    }

    private static string DerivedType(string file) => file == MediaRoutes.Tiles ? "application/xml" : "image/jpeg";

    // Originals are whatever was uploaded: only images are shown, the rest (e.g. HTML) is downloaded.
    private static IResult ServeOriginal(Stream content, string fileName) =>
        ContentTypes.TryGetContentType(fileName, out var type) && InlineTypes.Contains(type)
            ? Results.Stream(content, type)
            : Results.Stream(content, "application/octet-stream", fileName);
}
