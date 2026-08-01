using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OsuMetric.Core.Interfaces;
using OsuMetric.Core.Models;

namespace OsuMetric.Core.ViewModels;

/// <summary>
/// Форматирует CachedScore для Score Details — см. Docs/UI_SPEC.md "Score Details".
/// Открывается как оверлей поверх LibraryView (LibraryViewModel.SelectedScoreDetails),
/// не через NavigationService, чтобы не терять фильтры/скролл списка позади.
/// </summary>
public partial class ScoreDetailsViewModel : ViewModelBase
{
    private readonly Action onClose;
    private readonly IAnalysisRunner analysisRunner;
    private readonly IScoreService scoreService;

    public CachedScore Score { get; private set; }

    public ScoreDetailsViewModel(CachedScore score, Action onClose, IAnalysisRunner analysisRunner, IScoreService scoreService)
    {
        Score = score;
        this.onClose = onClose;
        this.analysisRunner = analysisRunner;
        this.scoreService = scoreService;
    }

    public string Title => Score.Title;
    public string Artist => Score.Artist;
    public string Difficulty => Score.Difficulty;
    public string Creator => Score.Creator;
    public string Rank => Score.Rank;
    public string Ruleset => Score.Ruleset;
    public double Accuracy => Score.Accuracy;
    public double? PP => Score.PP;
    public int Combo => Score.Combo;
    public int? MaxComboPossible => Score.Score.MaxComboPossible;
    public IReadOnlyList<string> Mods => Score.Mods;
    public DateTimeOffset Date => Score.Date;
    public bool Passed => Score.Passed;
    public bool HasReplay => Score.HasReplay;

    public double Stars => Score.Stars;
    public double BPM => Score.BPM;
    public double CS => Score.Score.Beatmap.CS;
    public double AR => Score.Score.Beatmap.AR;
    public double OD => Score.Score.Beatmap.OD;
    public double HP => Score.Score.Beatmap.HP;
    public int Objects => Score.Score.Beatmap.Objects;
    public string LengthFormatted => Score.Score.Beatmap.LengthFormatted;
    public string Status => Score.Score.Beatmap.Status;
    public long OnlineId => Score.Score.Beatmap.OnlineId;
    public string Hash => Score.Score.Beatmap.Hash;

    public int? Misses => Score.Analysis?.Misses;
    public int? ComboBreaks => Score.Analysis?.ComboBreaks;
    public double? MissRate => Score.Analysis?.MissRate;
    public double? PerfectRate => Score.Analysis?.PerfectRate;
    public double? GreatRate => Score.Analysis?.GreatRate;
    public double? ComboEfficiency => Score.Analysis?.ComboEfficiency;

    public string? SkillCategory => Score.Analysis?.SkillCategory;
    public string? PrimarySkill => Score.Analysis?.Skills?.PrimarySkill;
    public string? WeakestSkill => Score.Analysis?.Skills?.WeakestSkill;

    // Реплей-метрики — доступны только если был локальный .osr и симуляция прошла успешно
    public bool HasReplayMetrics => Score.Analysis?.Skills?.Replay?.Available == true;
    public double? UnstableRate => Score.Analysis?.Skills?.Replay?.UnstableRate;
    public double? MeanHitOffsetMs => Score.Analysis?.Skills?.Replay?.MeanHitOffsetMs;
    public double? AimConsistency => Score.Analysis?.Skills?.Replay?.AimConsistency;
    public double? LnReleaseUnstableRate => Score.Analysis?.Skills?.Replay?.LnReleaseUnstableRate;
    public double? ColCoordinationScore => Score.Analysis?.Skills?.Replay?.ColCoordinationScore;

    public IReadOnlyList<SkillDisplayItem> Skills => BuildSkills();

    [ObservableProperty]
    public partial bool IsAnalyzingReplay { get; set; }

    [ObservableProperty]
    public partial string? ReplayAnalysisStage { get; set; }

    /// <summary>Кнопка "Analyze Replay" видна только если реплей есть локально и ещё не разобран</summary>
    public bool CanAnalyzeReplay => HasReplay && !HasReplayMetrics && !IsAnalyzingReplay;

    partial void OnIsAnalyzingReplayChanged(bool value) => OnPropertyChanged(nameof(CanAnalyzeReplay));

    private List<SkillDisplayItem> BuildSkills()
    {
        var profile = Score.Analysis?.Skills;
        if (profile == null)
            return new();

        return profile.Skills
            .OrderByDescending(kv => kv.Value)
            .Select(kv => new SkillDisplayItem
            {
                Name = kv.Key,
                Value = kv.Value,
                Level = profile.SkillLevels.GetValueOrDefault(kv.Key, "")
            })
            .ToList();
    }

    [RelayCommand]
    private void Close() => onClose();

    [RelayCommand]
    private async Task AnalyzeReplay()
    {
        if (!CanAnalyzeReplay)
            return;

        IsAnalyzingReplay = true;
        ReplayAnalysisStage = "Starting engine...";

        try
        {
            var progress = new Progress<string>(stage => ReplayAnalysisStage = stage);
            bool ok = await analysisRunner.AnalyzeReplayAsync(Score.Id, progress);

            if (ok)
            {
                await scoreService.LoadAsync();

                var updated = scoreService.Scores.FirstOrDefault(s => s.Id == Score.Id);
                if (updated != null)
                {
                    Score = updated;
                    RefreshFromScore();
                }
            }
            else
            {
                ReplayAnalysisStage = "Analysis failed";
            }
        }
        finally
        {
            IsAnalyzingReplay = false;
        }
    }

    private void RefreshFromScore()
    {
        OnPropertyChanged(nameof(Accuracy));
        OnPropertyChanged(nameof(PP));
        OnPropertyChanged(nameof(Combo));
        OnPropertyChanged(nameof(MaxComboPossible));
        OnPropertyChanged(nameof(Misses));
        OnPropertyChanged(nameof(ComboBreaks));
        OnPropertyChanged(nameof(MissRate));
        OnPropertyChanged(nameof(PerfectRate));
        OnPropertyChanged(nameof(GreatRate));
        OnPropertyChanged(nameof(ComboEfficiency));
        OnPropertyChanged(nameof(SkillCategory));
        OnPropertyChanged(nameof(PrimarySkill));
        OnPropertyChanged(nameof(WeakestSkill));
        OnPropertyChanged(nameof(HasReplayMetrics));
        OnPropertyChanged(nameof(UnstableRate));
        OnPropertyChanged(nameof(MeanHitOffsetMs));
        OnPropertyChanged(nameof(AimConsistency));
        OnPropertyChanged(nameof(LnReleaseUnstableRate));
        OnPropertyChanged(nameof(ColCoordinationScore));
        OnPropertyChanged(nameof(Skills));
        OnPropertyChanged(nameof(CanAnalyzeReplay));
    }
}
