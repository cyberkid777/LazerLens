using Avalonia.Controls;
using Avalonia.Input;
using OsuMetric.Core.ViewModels;

namespace OsuMetric.Desktop.Views;

public partial class LibraryView : UserControl
{
    // Должны совпадать с Border.ScoreCard (Width) и StackPanel Spacing в этом файле/Controls.axaml.
    private const double CardWidth = 270;
    private const double CardSpacing = 8;

    public LibraryView()
    {
        InitializeComponent();
    }

    // Клик мимо карточки деталей (по затемнённому фону) закрывает оверлей.
    // e.Source == sender гарантирует что клик был по самому Border, а не всплыл из контента.
    private void OnBackdropPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source == sender && DataContext is LibraryViewModel vm)
            vm.CloseDetailsCommand.Execute(null);
    }

    // Пересчитывает число колонок карточек по реальной ширине контейнера при resize окна.
    // VisibleScoreRows виртуализируется по строкам (нет virtualizing wrap-панели в этой версии
    // Avalonia — см. LibraryViewModel), поэтому число карточек в строке нужно знать заранее,
    // а не просто перетекать их как WrapPanel.
    private void OnScoreGridSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (DataContext is not LibraryViewModel vm)
            return;

        int columns = Math.Max(1, (int)((e.NewSize.Width + CardSpacing) / (CardWidth + CardSpacing)));
        vm.GridColumns = columns;
    }
}
