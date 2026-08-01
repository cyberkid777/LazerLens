namespace OsuMetric.Core.Services;

/// <summary>
/// Находит на диске то, что нужно для общения с Engine (OsuLazerExporter): папку с
/// экспортированными JSON и сам exe экспортёра. И то, и другое лежит не рядом с
/// exe самого GUI, а в дереве репозитория — поднимаемся вверх от BaseDirectory.
/// </summary>
public static class EngineLocator
{
    /// <summary>Папка, где лежат/появятся scores.json/analysis.json/player_profile.json</summary>
    public static string FindExportDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "scores.json")))
                return directory.FullName;

            directory = directory.Parent;
        }

        return AppContext.BaseDirectory;
    }

    /// <summary>Путь к OsuLazerExporter.exe, null если не найден (например, до первой сборки)</summary>
    public static string? FindExporterExePath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "OsuLazerExporter.csproj")))
            {
                foreach (var configuration in new[] { "Debug", "Release" })
                {
                    string exePath = Path.Combine(directory.FullName, "bin", configuration, "net9.0", "OsuLazerExporter.exe");
                    if (File.Exists(exePath))
                        return exePath;
                }

                return null;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
