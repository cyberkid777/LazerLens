using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OsuMetric.Core.Interfaces;
using OsuMetric.Core.Models;

namespace OsuMetric.Core.ViewModels;

public enum ScoreSortMode
{
    Newest,
    Oldest,
    Accuracy,
    PP,
    Stars,
    Length,
    BPM,
    Combo,
    MissCount,
    Alphabetical
}

/// <summary>
/// Поиск/фильтры/сортировка работают поверх IScoreService.Scores (загружается один раз) —
/// см. Docs/DATA_FLOW.md "Search Flow" / "Filter Flow" / "Sorting Flow": ни одно из них
/// не должно перечитывать JSON.
/// </summary>
public partial class LibraryViewModel : ViewModelBase
{
    private const int SearchDebounceMs = 250;

    private readonly IScoreService scoreService;
    private readonly IAnalysisRunner analysisRunner;
    private CancellationTokenSource? searchDebounce;

    public IReadOnlyList<string> AvailableRulesets { get; } = new[] { "osu", "mania" };

    public IReadOnlyList<ScoreSortMode> SortModes { get; } = Enum.GetValues<ScoreSortMode>();

    public string Title => "Scores";

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    // Переприсваивается целиком в ApplyFilters (не мутируется поэлементно) — это единственное
    // уведомление об изменении вместо ~N Add-событий, см. Docs/DATA_FLOW.md "Performance Goals".
    [ObservableProperty]
    public partial IReadOnlyList<CachedScore> VisibleScores { get; set; } = new List<CachedScore>();

    /// <summary>VisibleScores порезанные на строки по GridColumns — то, что реально биндится в UI</summary>
    [ObservableProperty]
    public partial IReadOnlyList<IReadOnlyList<CachedScore>> VisibleScoreRows { get; set; } = new List<IReadOnlyList<CachedScore>>();

    // Avalonia в этой версии не даёт виртуализирующую wrap-панель (нет ItemsRepeater/WrapLayout) —
    // группируем карточки в строки и виртуализируем по строкам через VirtualizingStackPanel,
    // иначе список из тысяч скоров тормозит при каждом фильтре/поиске. Число колонок считает
    // View по реальной ширине контейнера (см. LibraryView.axaml.cs) и присваивает сюда —
    // ViewModel остаётся в неведении о пикселях, но владеет самой группировкой.
    [ObservableProperty]
    public partial int GridColumns { get; set; } = 3;

    [ObservableProperty]
    public partial string SearchText { get; set; } = "";

    [ObservableProperty]
    public partial string? RulesetFilter { get; set; }

    [ObservableProperty]
    public partial bool? PassedFilter { get; set; }

    [ObservableProperty]
    public partial bool? ReplayAvailableFilter { get; set; }

    [ObservableProperty]
    public partial double? MinStars { get; set; }

    [ObservableProperty]
    public partial double? MaxStars { get; set; }

    [ObservableProperty]
    public partial double? MinAccuracy { get; set; }

    [ObservableProperty]
    public partial double? MaxAccuracy { get; set; }

    [ObservableProperty]
    public partial double? MinPP { get; set; }

    [ObservableProperty]
    public partial double? MaxPP { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateFrom { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? DateTo { get; set; }

    [ObservableProperty]
    public partial ScoreSortMode SortMode { get; set; } = ScoreSortMode.Newest;

    [ObservableProperty]
    public partial CachedScore? SelectedScore { get; set; }

    [ObservableProperty]
    public partial ScoreDetailsViewModel? SelectedScoreDetails { get; set; }

    public bool HasResults => VisibleScores.Count > 0;

    public bool ShowEmptyState => !IsLoading && !HasResults;

    public bool IsDetailsOpen => SelectedScoreDetails != null;

    public LibraryViewModel(IScoreService scoreService, IAnalysisRunner analysisRunner)
    {
        this.scoreService = scoreService;
        this.analysisRunner = analysisRunner;

        // Массовый пере-анализ (кнопка в шапке) и точечный анализ реплея из ScoreDetails
        // оба заканчиваются LoadAsync на этом же сервисе — просто переприменяем фильтры.
        scoreService.ScoresReloaded += ApplyFilters;

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        IsLoading = true;

        if (!scoreService.IsLoaded)
            await scoreService.LoadAsync();

        ApplyFilters();
        IsLoading = false;
    }

    partial void OnSearchTextChanged(string value) => DebounceApplyFilters();
    partial void OnRulesetFilterChanged(string? value) => ApplyFilters();
    partial void OnPassedFilterChanged(bool? value) => ApplyFilters();
    partial void OnReplayAvailableFilterChanged(bool? value) => ApplyFilters();
    partial void OnMinStarsChanged(double? value) => ApplyFilters();
    partial void OnMaxStarsChanged(double? value) => ApplyFilters();
    partial void OnMinAccuracyChanged(double? value) => ApplyFilters();
    partial void OnMaxAccuracyChanged(double? value) => ApplyFilters();
    partial void OnMinPPChanged(double? value) => ApplyFilters();
    partial void OnMaxPPChanged(double? value) => ApplyFilters();
    partial void OnDateFromChanged(DateTimeOffset? value) => ApplyFilters();
    partial void OnDateToChanged(DateTimeOffset? value) => ApplyFilters();
    partial void OnSortModeChanged(ScoreSortMode value) => ApplyFilters();
    partial void OnIsLoadingChanged(bool value) => OnPropertyChanged(nameof(ShowEmptyState));
    partial void OnGridColumnsChanged(int value) => RebuildRows();

    partial void OnVisibleScoresChanged(IReadOnlyList<CachedScore> value)
    {
        OnPropertyChanged(nameof(HasResults));
        OnPropertyChanged(nameof(ShowEmptyState));
    }

    partial void OnSelectedScoreChanged(CachedScore? value)
    {
        SelectedScoreDetails = value is null ? null : new ScoreDetailsViewModel(value, CloseDetails, analysisRunner, scoreService);
        OnPropertyChanged(nameof(IsDetailsOpen));
    }

    [RelayCommand]
    private void SelectScore(CachedScore score) => SelectedScore = score;

    [RelayCommand]
    private void CloseDetails() => SelectedScore = null;

    [RelayCommand]
    private void ClearFilters()
    {
        RulesetFilter = null;
        PassedFilter = null;
        ReplayAvailableFilter = null;
        MinStars = MaxStars = null;
        MinAccuracy = MaxAccuracy = null;
        MinPP = MaxPP = null;
        DateFrom = DateTo = null;
        SearchText = "";
        ApplyFilters();
    }

    private void DebounceApplyFilters()
    {
        searchDebounce?.Cancel();
        var cts = new CancellationTokenSource();
        searchDebounce = cts;

        _ = DebounceAsync(cts.Token);
    }

    private async Task DebounceAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(SearchDebounceMs, token);
            ApplyFilters();
        }
        catch (TaskCanceledException)
        {
        }
    }

    private void ApplyFilters()
    {
        IEnumerable<CachedScore> query = scoreService.Scores;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            string term = SearchText.Trim();
            query = query.Where(cached => MatchesSearch(cached, term));
        }

        if (RulesetFilter is { } ruleset)
            query = query.Where(cached => cached.Ruleset == ruleset);

        if (PassedFilter is { } passed)
            query = query.Where(cached => cached.Passed == passed);

        if (ReplayAvailableFilter is { } replay)
            query = query.Where(cached => cached.HasReplay == replay);

        if (MinStars is { } minStars)
            query = query.Where(cached => cached.Stars >= minStars);

        if (MaxStars is { } maxStars)
            query = query.Where(cached => cached.Stars <= maxStars);

        if (MinAccuracy is { } minAccuracy)
            query = query.Where(cached => cached.Accuracy >= minAccuracy);

        if (MaxAccuracy is { } maxAccuracy)
            query = query.Where(cached => cached.Accuracy <= maxAccuracy);

        if (MinPP is { } minPP)
            query = query.Where(cached => (cached.PP ?? 0) >= minPP);

        if (MaxPP is { } maxPP)
            query = query.Where(cached => (cached.PP ?? 0) <= maxPP);

        if (DateFrom is { } dateFrom)
            query = query.Where(cached => cached.Date >= dateFrom);

        if (DateTo is { } dateTo)
            query = query.Where(cached => cached.Date <= dateTo);

        VisibleScores = Sort(query, SortMode).ToList();
        RebuildRows();
    }

    /// <summary>
    /// Только перегруппировывает уже отфильтрованные/отсортированные VisibleScores в строки —
    /// вызывается и после ApplyFilters, и отдельно при изменении GridColumns (resize окна),
    /// чтобы resize не повторял поиск/фильтрацию/сортировку.
    /// </summary>
    private void RebuildRows()
    {
        VisibleScoreRows = VisibleScores
            .Chunk(Math.Max(1, GridColumns))
            .Select(chunk => (IReadOnlyList<CachedScore>)chunk)
            .ToList();
    }

    private static bool MatchesSearch(CachedScore cached, string term) =>
        Contains(cached.Title, term) ||
        Contains(cached.Artist, term) ||
        Contains(cached.Creator, term) ||
        Contains(cached.Difficulty, term) ||
        Contains(cached.Score.Beatmap.Hash, term) ||
        Contains(cached.Score.Beatmap.Md5Hash, term) ||
        Contains(cached.Score.Beatmap.OnlineId.ToString(), term) ||
        cached.Mods.Any(mod => Contains(mod, term));

    private static bool Contains(string source, string term) =>
        source.Contains(term, StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<CachedScore> Sort(IEnumerable<CachedScore> scores, ScoreSortMode mode) => mode switch
    {
        ScoreSortMode.Newest => scores.OrderByDescending(cached => cached.Date),
        ScoreSortMode.Oldest => scores.OrderBy(cached => cached.Date),
        ScoreSortMode.Accuracy => scores.OrderByDescending(cached => cached.Accuracy),
        ScoreSortMode.PP => scores.OrderByDescending(cached => cached.PP ?? 0),
        ScoreSortMode.Stars => scores.OrderByDescending(cached => cached.Stars),
        ScoreSortMode.Length => scores.OrderByDescending(cached => cached.Score.Beatmap.Length),
        ScoreSortMode.BPM => scores.OrderByDescending(cached => cached.BPM),
        ScoreSortMode.Combo => scores.OrderByDescending(cached => cached.Combo),
        ScoreSortMode.MissCount => scores.OrderBy(cached => cached.Analysis?.Misses ?? 0),
        ScoreSortMode.Alphabetical => scores.OrderBy(cached => cached.Title, StringComparer.OrdinalIgnoreCase),
        _ => scores
    };
}
