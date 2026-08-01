using Avalonia.Controls;
using Avalonia.Media;
using Microsoft.Extensions.DependencyInjection;
using OsuMetric.Core.ViewModels;
using OsuMetric.Desktop.Services;

namespace OsuMetric.Desktop.Views;

public partial class ScoreDetailsView : UserControl
{
    private CancellationTokenSource? loadCts;

    public ScoreDetailsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        loadCts?.Cancel();
        BackgroundImageElement.Source = null;
        BackgroundImageElement.Opacity = 0;

        if (DataContext is not ScoreDetailsViewModel vm)
            return;

        var cts = new CancellationTokenSource();
        loadCts = cts;
        _ = LoadBackgroundAsync(vm, cts.Token);
    }

    private async Task LoadBackgroundAsync(ScoreDetailsViewModel vm, CancellationToken token)
    {
        var cache = App.Services.GetService<IBeatmapImageCache>();
        if (cache is null)
            return;

        IImage? image;
        try
        {
            image = await cache.GetBackgroundAsync(vm.Score, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (token.IsCancellationRequested)
            return;

        BackgroundImageElement.Source = image;
        BackgroundImageElement.Opacity = image is null ? 0 : 1;
    }
}
