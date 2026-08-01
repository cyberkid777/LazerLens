using Avalonia.Controls;
using Avalonia.Input;
using OsuMetric.Core.ViewModels;

namespace OsuMetric.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnSidebarPointerEntered(object? sender, PointerEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
            vm.IsSidebarExpanded = true;
    }

    private void OnSidebarPointerExited(object? sender, PointerEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
            vm.IsSidebarExpanded = false;
    }
}
