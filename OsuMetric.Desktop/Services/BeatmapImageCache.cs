using System.Collections.Concurrent;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using OsuMetric.Core.Interfaces;
using OsuMetric.Core.Models;

namespace OsuMetric.Desktop.Services;

public class BeatmapImageCache : IBeatmapImageCache
{
    private readonly IBeatmapImageService imageService;
    private readonly ConcurrentDictionary<string, IImage?> cache = new();

    public BeatmapImageCache(IBeatmapImageService imageService)
    {
        this.imageService = imageService;
    }

    public async Task<IImage?> GetBackgroundAsync(CachedScore score, CancellationToken cancellationToken = default)
    {
        string? path = imageService.ResolveBackgroundPath(score);
        if (path == null)
            return null;

        if (cache.TryGetValue(path, out var cached))
            return cached;

        try
        {
            var bitmap = await Task.Run(() =>
            {
                using var stream = File.OpenRead(path);
                return new Bitmap(stream);
            }, cancellationToken);

            cache[path] = bitmap;
            return bitmap;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // Битый/нечитаемый файл фона — карточка просто останется с градиентом-заглушкой
            cache[path] = null;
            return null;
        }
    }
}
