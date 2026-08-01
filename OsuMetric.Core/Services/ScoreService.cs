using System.Text.Json;
using OsuLazerExporter.Models;
using OsuMetric.Core.Interfaces;
using OsuMetric.Core.Models;

namespace OsuMetric.Core.Services;

public class ScoreService : IScoreService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly string? exportDirectoryOverride;
    private List<CachedScore> scores = new();

    public ScoreService(string? exportDirectory = null)
    {
        exportDirectoryOverride = exportDirectory;
    }

    public IReadOnlyList<CachedScore> Scores => scores;

    public bool IsLoaded { get; private set; }

    public string? LoadError { get; private set; }

    public event Action? ScoresReloaded;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        LoadError = null;

        try
        {
            string directory = ResolveExportDirectory();

            var exportedScores = await ReadJsonAsync<List<ExportScore>>(
                Path.Combine(directory, "scores.json"), cancellationToken) ?? new();

            var analyses = await ReadJsonAsync<List<ScoreAnalysis>>(
                Path.Combine(directory, "analysis.json"), cancellationToken) ?? new();

            // Дубликаты ScoreId в analysis.json не должны валить всю загрузку — просто
            // берём последний встреченный анализ для такого Id.
            var analysisById = new Dictionary<Guid, ScoreAnalysis>();
            foreach (var analysis in analyses)
                analysisById[analysis.ScoreId] = analysis;

            scores = exportedScores
                .Select(score => new CachedScore
                {
                    Score = score,
                    Analysis = analysisById.GetValueOrDefault(score.Id)
                })
                .ToList();

            IsLoaded = true;
            ScoresReloaded?.Invoke();
        }
        catch (Exception ex)
        {
            LoadError = ex.Message;
            scores = new();
            IsLoaded = false;
        }
    }

    private static async Task<T?> ReadJsonAsync<T>(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
            return default;

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
    }

    private string ResolveExportDirectory() =>
        exportDirectoryOverride is { } overrideDir && Directory.Exists(overrideDir)
            ? overrideDir
            : EngineLocator.FindExportDirectory();
}
