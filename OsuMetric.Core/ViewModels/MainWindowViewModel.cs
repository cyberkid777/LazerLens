using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OsuMetric.Core.Interfaces;

namespace OsuMetric.Core.ViewModels;

/// <summary>
/// Владеет каркасом окна: боковое меню, текущая страница, состояние сайдбара.
/// Сама страница (CurrentPage) приходит из INavigationService.
/// </summary>
public partial class MainWindowViewModel : ViewModelBase
{
    private readonly INavigationService navigation;
    private readonly IAnalysisRunner analysisRunner;
    private readonly IScoreService scoreService;

    [ObservableProperty]
    public partial ViewModelBase? CurrentPage { get; set; }

    [ObservableProperty]
    public partial NavigationItem? SelectedItem { get; set; }

    [ObservableProperty]
    public partial bool IsSidebarExpanded { get; set; }

    [ObservableProperty]
    public partial bool IsAnalyzingScores { get; set; }

    [ObservableProperty]
    public partial string AnalysisStatusText { get; set; } = "";

    [ObservableProperty]
    public partial bool AnalysisProgressIsIndeterminate { get; set; } = true;

    /// <summary>0..1 — Value для ProgressBar (Maximum=1), обновляется только пока не indeterminate</summary>
    [ObservableProperty]
    public partial double AnalysisProgressFraction { get; set; }

    public IReadOnlyList<NavigationItem> NavigationItems { get; }

    public MainWindowViewModel(INavigationService navigation, IAnalysisRunner analysisRunner, IScoreService scoreService)
    {
        this.navigation = navigation;
        this.analysisRunner = analysisRunner;
        this.scoreService = scoreService;
        navigation.CurrentViewModelChanged += () => CurrentPage = navigation.CurrentViewModel;

        NavigationItems =
        [
            new NavigationItem { Label = "Dashboard",      Symbol = "Home",          ViewModelType = typeof(DashboardViewModel) },
            new NavigationItem { Label = "Scores",         Symbol = "MusicNote2",    ViewModelType = typeof(LibraryViewModel) },
            new NavigationItem { Label = "Beatmaps",       Symbol = "Map",           ViewModelType = typeof(BeatmapsViewModel) },
            new NavigationItem { Label = "Statistics",     Symbol = "DataTrending",  ViewModelType = typeof(StatisticsViewModel) },
            new NavigationItem { Label = "Player Profile", Symbol = "Person",        ViewModelType = typeof(PlayerProfileViewModel) },
            new NavigationItem { Label = "Settings",       Symbol = "Settings",      ViewModelType = typeof(SettingsViewModel) },
        ];

        // Не навигируем сюда синхронно: конструирование первой страницы (в частности,
        // Dashboard с LiveCharts2 PolarChart) до того как окно показано и цикл диспетчера
        // Avalonia реально запущен, вызывало зависание при первом же открытии. Desktop
        // (App.axaml.cs) вызывает NavigateToInitialPage() через Dispatcher.UIThread.Post
        // уже после присвоения MainWindow — здесь только готовим список пунктов меню.
    }

    /// <summary>Показывает страницу по умолчанию — вызывается из Desktop после того как окно уже создано</summary>
    public void NavigateToInitialPage()
    {
        var item = NavigationItems[0];
        SelectedItem = item;
        item.IsSelected = true;
        navigation.NavigateTo(item.ViewModelType);
    }

    [RelayCommand]
    private void NavigateToItem(NavigationItem item)
    {
        if (SelectedItem == item)
            return;

        if (SelectedItem != null)
            SelectedItem.IsSelected = false;

        item.IsSelected = true;
        SelectedItem = item;
        navigation.NavigateTo(item.ViewModelType);
    }

    [RelayCommand]
    private async Task AnalyzeScores()
    {
        if (IsAnalyzingScores)
            return;

        IsAnalyzingScores = true;
        AnalysisProgressIsIndeterminate = true;
        AnalysisProgressFraction = 0;
        AnalysisStatusText = "Scanning osu! database...";

        try
        {
            var progress = new Progress<AnalysisProgress>(p =>
            {
                AnalysisProgressIsIndeterminate = false;
                AnalysisProgressFraction = p.Total > 0 ? (double)p.Current / p.Total : 0;
                AnalysisStatusText = $"{p.Stage}... {p.Current}/{p.Total}";
            });

            bool ok = await analysisRunner.ReanalyzeAllScoresAsync(progress);

            if (ok)
            {
                AnalysisStatusText = "Done";
                await scoreService.LoadAsync();
            }
            else
            {
                AnalysisStatusText = "Analysis failed";
            }
        }
        finally
        {
            IsAnalyzingScores = false;
        }
    }
}
