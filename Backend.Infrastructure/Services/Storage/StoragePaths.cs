namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Storage;

/// <summary>
/// File layout shared by every storage: the original is "{guid}_{name}" and its derived files live
/// under "{guid}_{name}.d/". Moving between storages only takes copying the files.
/// </summary>
internal static class StoragePaths
{
    public const string UrlPrefix = "/uploads/";
    private const int MaxNameLength = 100;

    /// <summary>Unique, safe key for a new file. Long names keep their end, where the extension is.</summary>
    public static string NewKey(string fileName)
    {
        var safeName = string.Concat(fileName.Select(c =>
            char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '_'));
        if (safeName.Length > MaxNameLength) safeName = safeName[^MaxNameLength..];
        return $"{Guid.NewGuid()}_{safeName}";
    }

    public static string ToUrl(string key) => UrlPrefix + key;

    /// <summary>Key of a stored URL. Only the last segment counts, so it can't point outside the storage.</summary>
    public static string ToKey(string fileUrl) => Path.GetFileName(fileUrl);

    public static string DerivedFolder(string fileUrl) => ToKey(fileUrl) + ".d/";
}
