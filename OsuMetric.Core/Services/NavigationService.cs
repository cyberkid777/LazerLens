using OsuMetric.Core.Interfaces;
using OsuMetric.Core.ViewModels;

namespace OsuMetric.Core.Services;

/// <summary>
/// Резолвит ViewModel через DI (IServiceProvider), поэтому каждая страница может свободно
/// принимать в конструктор любые сервисы, зарегистрированные в контейнере.
/// </summary>
public class NavigationService : INavigationService
{
    private readonly IServiceProvider services;

    public NavigationService(IServiceProvider services)
    {
        this.services = services;
    }

    public ViewModelBase? CurrentViewModel { get; private set; }

    public event Action? CurrentViewModelChanged;

    public void NavigateTo<TViewModel>() where TViewModel : ViewModelBase
        => NavigateTo(typeof(TViewModel));

    public void NavigateTo(Type viewModelType)
    {
        if (services.GetService(viewModelType) is not ViewModelBase viewModel)
            throw new InvalidOperationException($"ViewModel {viewModelType.Name} не зарегистрирован в DI-контейнере");

        CurrentViewModel = viewModel;
        CurrentViewModelChanged?.Invoke();
    }
}
