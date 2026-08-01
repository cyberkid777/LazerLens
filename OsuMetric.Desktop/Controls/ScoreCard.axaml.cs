using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Microsoft.Extensions.DependencyInjection;
using OsuMetric.Core.Models;
using OsuMetric.Desktop.Services;

namespace OsuMetric.Desktop.Controls;

public partial class ScoreCard : UserControl
{
    public static readonly StyledProperty<ICommand?> SelectCommandProperty =
        AvaloniaProperty.Register<ScoreCard, ICommand?>(nameof(SelectCommand));

    public static readonly StyledProperty<IImage?> BackgroundImageProperty =
        AvaloniaProperty.Register<ScoreCard, IImage?>(nameof(BackgroundImage));

    public ICommand? SelectCommand
    {
        get => GetValue(SelectCommandProperty);
        set => SetValue(SelectCommandProperty, value);
    }

    public IImage? BackgroundImage
    {
        get => GetValue(BackgroundImageProperty);
        set => SetValue(BackgroundImageProperty, value);
    }

    private CancellationTokenSource? loadCts;

    public ScoreCard()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    // ItemsRepeater переиспользует контейнеры при скролле — DataContext одной и той же
    // ScoreCard будет меняться много раз, нужно отменять предыдущую загрузку и сбрасывать фон.
    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        loadCts?.Cancel();
        BackgroundImage = null;
        BackgroundImageElement.Opacity = 0;

        if (DataContext is not CachedScore score)
            return;

        var cts = new CancellationTokenSource();
        loadCts = cts;
        _ = LoadBackgroundAsync(score, cts.Token);
    }

    private async Task LoadBackgroundAsync(CachedScore score, CancellationToken token)
    {
        var cache = App.Services.GetService<IBeatmapImageCache>();
        if (cache is null)
            return;

        IImage? image;
        try
        {
            image = await cache.GetBackgroundAsync(score, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (token.IsCancellationRequested)
            return;

        BackgroundImage = image;
        BackgroundImageElement.Opacity = image is null ? 0 : 1;
    }
}
