using CommunityToolkit.Mvvm.ComponentModel;

namespace Messenger.Client.Core.Owner.ViewModels;

public sealed class ShellViewModel : ObservableObject
{
    private readonly OwnerApiClient _api;
    private readonly string _baseUrl;
    private object _currentView;

    public ShellViewModel(string baseUrl)
    {
        _baseUrl = baseUrl;
        _api = new OwnerApiClient(baseUrl);
        _currentView = CreateLoginView();
    }

    public object CurrentView
    {
        get => _currentView;
        private set => SetProperty(ref _currentView, value);
    }

    private LoginViewModel CreateLoginView()
    {
        var vm = new LoginViewModel(_api);
        vm.LoggedIn += response => { _ = EnterMainAsync(); };
        return vm;
    }

    private async Task EnterMainAsync()
    {
        var main = new MainViewModel(_api, _baseUrl);
        CurrentView = main;
        await main.LoadAllAsync();
    }
}
