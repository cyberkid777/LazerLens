using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using OsuMetric.Core.Interfaces;
using OsuMetric.Core.Services;
using OsuMetric.Core.ViewModels;
using OsuMetric.Desktop.Services;
using OsuMetric.Desktop.Views;

namespace OsuMetric.Desktop;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        Services = BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainWindowViewModel = Services.GetRequiredService<MainWindowViewModel>();

            desktop.MainWindow = new MainWindow
            {
                DataContext = mainWindowViewModel,
            };

            // Строим первую страницу только после того как окно уже создано и цикл диспетчера
            // реально качает сообщения, а не синхронно во время самого запуска приложения.
            Dispatcher.UIThread.Post(mainWindowViewModel.NavigateToInitialPage);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static IServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();

        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IScoreService, ScoreService>();
        services.AddSingleton<IBeatmapImageService, BeatmapImageService>();
        services.AddSingleton<IBeatmapImageCache, BeatmapImageCache>();
        services.AddSingleton<IAnalysisRunner, AnalysisRunner>();

        // Singleton, не Transient: страницы (и их View, см. ViewLocator) должны создаваться один
        // раз и переживать навигацию туда-обратно, а не пересоздаваться на каждый заход.
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<LibraryViewModel>();
        services.AddSingleton<BeatmapsViewModel>();
        services.AddSingleton<StatisticsViewModel>();
        services.AddSingleton<PlayerProfileViewModel>();
        services.AddSingleton<SettingsViewModel>();

        return services.BuildServiceProvider();
    }
}
