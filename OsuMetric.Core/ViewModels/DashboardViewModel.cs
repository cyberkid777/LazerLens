using CommunityToolkit.Mvvm.ComponentModel;
using OsuMetric.Core.Interfaces;
using OsuMetric.Core.Models;

namespace OsuMetric.Core.ViewModels;

/// <summary>
/// Хаб профиля игрока: выбор ника (клиент может содержать чужие импортированные реплеи/скоры)
/// и рулсета, усреднённый скиллсет (radar + distribution), персональная статистика.
/// Усредняет уже готовые ScoreAnalysis.Skills.Skills по выбранному игроку+рулсету —
/// не пересчитывает ничего, только агрегирует то, что уже посчитал Engine.
/// </summary>
public partial class DashboardViewModel : ViewModelBase
{
    private static readonly string[] OsuSkillOrder =
    {
        "FlowAim", "WideAngleAim", "Precision", "AimStamina", "Speed",
        "TappingStamina", "FingerControl", "DensityReading", "SliderControl", "Accuracy"
    };

    private static readonly string[] ManiaSkillOrder =
    {
        "Stream", "Chordstream", "JackSpeed", "Chordjack", "Stamina",
        "Density", "LnControl", "Technical", "TrillCoordination", "SvReading"
    };

    private readonly IScoreService scoreService;

    public string Title => "Dashboard";

    [ObservableProperty]
    public partial IReadOnlyList<string> AvailablePlayers { get; set; } = new List<string>();

    [ObservableProperty]
    public partial string? SelectedPlayer { get; set; }

    public IReadOnlyList<string> AvailableRulesets { get; } = new[] { "osu", "mania" };

    [ObservableProperty]
    public partial string SelectedRuleset { get; set; } = "mania";

    [ObservableProperty]
    public partial int TotalScores { get; set; }

    [ObservableProperty]
    public partial string LastPlayedText { get; set; } = "";

    [ObservableProperty]
    public partial double ReplayCoverage { get; set; }

    [ObservableProperty]
    public partial double AverageAccuracy { get; set; }

    [ObservableProperty]
    public partial double AverageStars { get; set; }

    [ObservableProperty]
    public partial double? HighestPP { get; set; }

    [ObservableProperty]
    public partial string MostPlayedLabel { get; set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<SkillDisplayItem> SkillDistribution { get; set; } = new List<SkillDisplayItem>();

    /// <summary>Значения 0..1 в порядке RadarLabels — вход для Controls/RadarChart (свой рендер, без LiveCharts2)</summary>
    [ObservableProperty]
    public partial IReadOnlyList<double> RadarValues { get; set; } = new List<double>();

    [ObservableProperty]
    public partial IReadOnlyList<string> RadarLabels { get; set; } = new List<string>();

    public bool HasData => TotalScores > 0;

    public DashboardViewModel(IScoreService scoreService)
    {
        this.scoreService = scoreService;
        scoreService.ScoresReloaded += Refresh;
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        if (!scoreService.IsLoaded)
            await scoreService.LoadAsync();

        Refresh();
    }

    partial void OnSelectedPlayerChanged(string? value) => Refresh();
    partial void OnSelectedRulesetChanged(string value) => Refresh();

    private void Refresh()
    {
        var allScores = scoreService.Scores;

        var players = allScores
            .GroupBy(s => s.PlayerName)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .ToList();

        AvailablePlayers = players;

        if (SelectedPlayer == null || !players.Contains(SelectedPlayer))
        {
            SelectedPlayer = players.FirstOrDefault();
            return; // OnSelectedPlayerChanged перевызовет Refresh с уже валидным игроком
        }

        var playerScores = allScores.Where(s => s.PlayerName == SelectedPlayer).ToList();

        // Если у выбранного игрока нет скоров в текущем рулсете — переключаемся на тот, где они есть
        if (!playerScores.Any(s => s.Ruleset == SelectedRuleset))
        {
            string? betterRuleset = playerScores
                .GroupBy(s => s.Ruleset)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefault();

            if (betterRuleset != null && betterRuleset != SelectedRuleset)
            {
                SelectedRuleset = betterRuleset;
                return; // OnSelectedRulesetChanged перевызовет Refresh
            }
        }

        var rulesetScores = playerScores.Where(s => s.Ruleset == SelectedRuleset).ToList();

        TotalScores = playerScores.Count;
        LastPlayedText = playerScores.Count > 0
            ? FormatRelativeDate(playerScores.Max(s => s.Date))
            : "Never";
        ReplayCoverage = playerScores.Count > 0
            ? (double)playerScores.Count(s => s.HasReplay) / playerScores.Count
            : 0;

        if (rulesetScores.Count > 0)
        {
            AverageAccuracy = rulesetScores.Average(s => s.Accuracy);
            AverageStars = rulesetScores.Average(s => s.Stars);
            HighestPP = rulesetScores.Max(s => s.PP);
            MostPlayedLabel = SelectedRuleset == "mania"
                ? $"{rulesetScores.GroupBy(s => s.Score.Beatmap.KeyCount).OrderByDescending(g => g.Count()).First().Key}K"
                : SelectedRuleset;
        }
        else
        {
            AverageAccuracy = 0;
            AverageStars = 0;
            HighestPP = null;
            MostPlayedLabel = "-";
        }

        string[] skillOrder = SelectedRuleset == "mania" ? ManiaSkillOrder : OsuSkillOrder;
        var averaged = AverageSkills(rulesetScores, skillOrder);
        var values = skillOrder.Select(name => averaged.GetValueOrDefault(name, 0)).ToList();

        SkillDistribution = skillOrder
            .Select(name => new SkillDisplayItem
            {
                Name = name,
                Value = averaged.GetValueOrDefault(name, 0),
                Level = LevelFor(averaged.GetValueOrDefault(name, 0), values)
            })
            .OrderByDescending(s => s.Value)
            .ToList();

        RadarValues = values;
        RadarLabels = skillOrder;

        OnPropertyChanged(nameof(HasData));
    }

    private static Dictionary<string, double> AverageSkills(IReadOnlyList<CachedScore> scores, string[] skillOrder)
    {
        var sums = skillOrder.ToDictionary(name => name, _ => 0.0);
        int count = 0;

        foreach (var score in scores)
        {
            var skills = score.Analysis?.Skills?.Skills;
            if (skills == null) continue;

            count++;
            foreach (var name in skillOrder)
                sums[name] += skills.GetValueOrDefault(name, 0);
        }

        if (count == 0)
            return sums;

        return sums.ToDictionary(kv => kv.Key, kv => kv.Value / count);
    }

    private static string LevelFor(double value, IReadOnlyList<double> all)
    {
        if (all.Count == 0) return "Weak";

        double max = all.Max();
        double avg = all.Average();

        return value >= max * 0.8 ? "Strong" : value >= avg * 0.8 ? "Average" : "Weak";
    }

    private static string FormatRelativeDate(DateTimeOffset date)
    {
        var diff = DateTimeOffset.UtcNow - date;

        if (diff.TotalDays < 1) return "Today";
        if (diff.TotalDays < 2) return "Yesterday";
        if (diff.TotalDays < 7) return $"{(int)diff.TotalDays} days ago";

        return date.ToLocalTime().ToString("d MMM yyyy");
    }
}
