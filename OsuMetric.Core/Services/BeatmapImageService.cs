using OsuLazerExporter.Analyzers;
using OsuMetric.Core.Interfaces;
using OsuMetric.Core.Models;

namespace OsuMetric.Core.Services;

public class BeatmapImageService : IBeatmapImageService
{
    public string? ResolveBackgroundPath(CachedScore score)
    {
        string? hash = score.Score.Beatmap.BackgroundFileHash;
        if (string.IsNullOrWhiteSpace(hash))
            return null;

        return OsuFileStore.GetFilePath(hash);
    }
}
