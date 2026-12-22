namespace UCR.EB.BioMicroscopeAdmin.Backend.Presentation;

/// <summary>URLs under which an image's files are served.</summary>
public static class MediaRoutes
{
    public const string Pattern = "/media/{id:int}/{**file}";

    public const string Original = "original";
    public const string Thumbnail = "thumbnail.jpg";
    public const string Tiles = "tiles.dzi";

    public static string UrlOf(int imageId, string file) => $"/media/{imageId}/{file}";
}
