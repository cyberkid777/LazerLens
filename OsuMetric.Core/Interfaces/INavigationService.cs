using OsuMetric.Core.ViewModels;

namespace OsuMetric.Core.Interfaces;

/// <summary>
/// Переключение между страницами приложения. ViewModel'и никогда не создают друг друга напрямую —
/// только через этот сервис, чтобы каждая страница получала зависимости через DI.
/// </summary>
public interface INavigationService
{
    ViewModelBase? CurrentViewModel { get; }

    event Action? CurrentViewModelChanged;

    void NavigateTo<TViewModel>() where TViewModel : ViewModelBase;

    void NavigateTo(Type viewModelType);
}
