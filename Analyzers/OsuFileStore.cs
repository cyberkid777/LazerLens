namespace OsuLazerExporter.Analyzers;

/// <summary>
/// Резолвит путь к файлу в content-addressed хранилище лазера.
/// Лазер хранит и .osu, и .osr в одном сторе: %appdata%\osu\files\{h[0]}\{h[0]}{h[1]}\{hash}
/// </summary>
public static class OsuFileStore
{
    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "osu", "files"
    );

    /// <summary>
    /// Строит путь к файлу по хешу. Возвращает null если файл не существует.
    /// </summary>
    public static string? GetFilePath(string hash)
    {
        if (string.IsNullOrWhiteSpace(hash) || hash.Length < 2)
            return null;

        var path = Path.Combine(Root, hash[..1], hash[..2], hash);
        return File.Exists(path) ? path : null;
    }
}
