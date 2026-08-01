using CommunityToolkit.Mvvm.ComponentModel;

namespace OsuMetric.Core.ViewModels;

/// <summary>Один пункт бокового меню: подпись, иконка (имя символа FluentIcons) и целевая страница.</summary>
public partial class NavigationItem : ObservableObject
{
    public required string Label { get; init; }
    public required string Symbol { get; init; }
    public required Type ViewModelType { get; init; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
