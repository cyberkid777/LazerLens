using Avalonia.Media;
using OsuMetric.Core.Models;

namespace OsuMetric.Desktop.Services;

/// <summary>Desktop-only (Avalonia Bitmap) — декодирует и кеширует фоны карт в памяти.</summary>
public interface IBeatmapImageCache
{
    Task<IImage?> GetBackgroundAsync(CachedScore score, CancellationToken cancellationToken = default);
}
