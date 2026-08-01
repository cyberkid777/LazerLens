using OsuLazerExporter.Models;

namespace OsuMetric.Core.Models;

/// <summary>
/// Объединяет ExportScore с его ScoreAnalysis, чтобы карточка скора не искала анализ
/// по отдельному списку — см. Docs/DATA_FLOW.md ("Every score card should have direct
/// access to its analysis"). Replay/BeatmapImage/Audio добавятся сюда позже, когда
/// появятся BeatmapService/MusicService.
/// </summary>
public class CachedScore
{
    public required ExportScore Score { get; init; }

    public ScoreAnalysis? Analysis { get; init; }

    public ReplayAnalysis? Replay { get; init; }

    public Guid Id => Score.Id;

    public string PlayerName => Score.PlayerName;

    public string Title => Score.Beatmap.Title;

    public string Artist => Score.Beatmap.Artist;

    public string Difficulty => Score.Beatmap.Difficulty;

    public string Creator => Score.Beatmap.Creator;

    public double Stars => Score.Beatmap.Stars;

    public double BPM => Score.Beatmap.BPM;

    public double Accuracy => Score.Accuracy;

    public double? PP => Score.PP;

    // Score.Combo — комбо на момент окончания рана (может быть низким после недавнего мисса).
    // Для отображения нужен реально набитый максимум за ран.
    public int Combo => Score.MaxComboHit;

    public string Rank => Score.Rank;

    public IReadOnlyList<string> Mods => Score.Mods;

    public DateTimeOffset Date => Score.Date;

    public bool Passed => Score.Passed;

    public string Ruleset => Score.PlayedRuleset;

    public bool HasReplay => Score.ReplayFileHash != null;
}
