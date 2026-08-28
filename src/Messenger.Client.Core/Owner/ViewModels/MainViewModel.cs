namespace Messenger.Client.Core.Owner.ViewModels;

/// <summary>Hosts the two owner console screens as tabs: licences and support chat.</summary>
public sealed class MainViewModel : IAsyncDisposable
{
    public MainViewModel(OwnerApiClient api, string baseUrl)
    {
        Licenses = new LicensesViewModel(api);
        Support = new SupportViewModel(api, baseUrl);
    }

    public LicensesViewModel Licenses { get; }
    public SupportViewModel Support { get; }

    public async Task LoadAllAsync()
    {
        await Licenses.RefreshAsync();
    }

    public async ValueTask DisposeAsync() => await Support.DisposeAsync();
}
