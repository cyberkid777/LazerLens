using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using OsuMetric.Core.ViewModels;

namespace OsuMetric.Desktop;

/// <summary>
/// Given a view model, returns the corresponding view if possible.
/// ViewModels live in OsuMetric.Core.ViewModels, Views live in OsuMetric.Desktop.Views —
/// map the namespace as well as the ViewModel/View suffix.
/// </summary>
[RequiresUnreferencedCode(
    "Default implementation of ViewLocator involves reflection which may be trimmed away.",
    Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
public class ViewLocator : IDataTemplate
{
    // Кешируем View по инстансу ViewModel — иначе каждая навигация пересоздаёт весь View,
    // включая любые тяжёлые контролы на нём. ConditionalWeakTable — ключи слабые, разовые
    // ViewModel (например ScoreDetailsViewModel, создаётся заново на каждый клик по карточке)
    // сами уйдут из кеша вместе со сборкой мусора, ничего вручную чистить не нужно.
    private readonly ConditionalWeakTable<object, Control> cache = new();

    public Control? Build(object? param)
    {
        if (param is null)
            return null;

        return cache.GetValue(param, BuildView);
    }

    private static Control BuildView(object param)
    {
        var name = param.GetType().FullName!
            .Replace("OsuMetric.Core.ViewModels", "OsuMetric.Desktop.Views", StringComparison.Ordinal)
            .Replace("ViewModel", "View", StringComparison.Ordinal);
        var type = Type.GetType(name);

        if (type != null)
            return (Control)Activator.CreateInstance(type)!;

        return new TextBlock { Text = "Not Found: " + name };
    }

    public bool Match(object? data)
    {
        return data is ViewModelBase;
    }
}
