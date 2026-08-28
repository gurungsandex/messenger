using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Messenger.Client.Core.Owner.ViewModels;

/// <summary>
/// Issue a licence to a customer/list the issued licences/revoke one -- the licence half of
/// the owner console. Fields on the issue form line up with <c>LicensePayload</c> in
/// Messenger.Licensing/License.cs: seats, per-user/total session caps, idle timeout, grace
/// period, validity window (as a day count from "now"), and feature flags typed as a
/// comma-separated list (kept simple -- see <c>LicenseFeature</c> for the known flag names).
/// </summary>
public sealed class LicensesViewModel : ObservableObject
{
    private readonly OwnerApiClient _api;
    private CustomerLicenseSummary? _selectedLicense;
    private string _errorMessage = string.Empty;
    private string _statusMessage = string.Empty;

    private string _customer = string.Empty;
    private int _maxSeats = 10;
    private long _maxFileBytes = 50 * 1024 * 1024;
    private int _maxSessionsPerUser = 2;
    private int _maxSessionsTotal = 20;
    private int _idleTimeoutSeconds = 1800;
    private int _gracePeriodDays = 14;
    private int _validDays = 365;
    private string _features = string.Empty;

    public LicensesViewModel(OwnerApiClient api)
    {
        _api = api;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        IssueCommand = new AsyncRelayCommand(IssueAsync, () => !string.IsNullOrWhiteSpace(Customer));
        RevokeCommand = new AsyncRelayCommand(RevokeAsync, () => SelectedLicense is not null);
    }

    public ObservableCollection<CustomerLicenseSummary> Licenses { get; } = [];

    public CustomerLicenseSummary? SelectedLicense
    {
        get => _selectedLicense;
        set
        {
            if (SetProperty(ref _selectedLicense, value))
                ((AsyncRelayCommand)RevokeCommand).NotifyCanExecuteChanged();
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string Customer
    {
        get => _customer;
        set
        {
            if (SetProperty(ref _customer, value))
                ((AsyncRelayCommand)IssueCommand).NotifyCanExecuteChanged();
        }
    }

    public int MaxSeats { get => _maxSeats; set => SetProperty(ref _maxSeats, value); }
    public long MaxFileBytes { get => _maxFileBytes; set => SetProperty(ref _maxFileBytes, value); }
    public int MaxSessionsPerUser { get => _maxSessionsPerUser; set => SetProperty(ref _maxSessionsPerUser, value); }
    public int MaxSessionsTotal { get => _maxSessionsTotal; set => SetProperty(ref _maxSessionsTotal, value); }
    public int IdleTimeoutSeconds { get => _idleTimeoutSeconds; set => SetProperty(ref _idleTimeoutSeconds, value); }
    public int GracePeriodDays { get => _gracePeriodDays; set => SetProperty(ref _gracePeriodDays, value); }
    public int ValidDays { get => _validDays; set => SetProperty(ref _validDays, value); }

    /// <summary>Comma-separated feature flags, e.g. "ad_sync,file_transfer,support_chat".</summary>
    public string Features { get => _features; set => SetProperty(ref _features, value); }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IAsyncRelayCommand IssueCommand { get; }
    public IAsyncRelayCommand RevokeCommand { get; }

    public async Task RefreshAsync()
    {
        try
        {
            var licenses = await _api.GetLicensesAsync();
            Licenses.Clear();
            foreach (var l in licenses) Licenses.Add(l);
            ErrorMessage = string.Empty;
        }
        catch (MessengerApiException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private async Task IssueAsync()
    {
        try
        {
            var features = Features.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            var request = new IssueLicenseRequest(
                Customer, MaxSeats, MaxFileBytes, MaxSessionsPerUser, MaxSessionsTotal,
                IdleTimeoutSeconds, GracePeriodDays, ValidDays, features);

            var result = await _api.IssueLicenseAsync(request);
            StatusMessage = $"Issued licence {result.LicenseId}.";
            ErrorMessage = string.Empty;
            Customer = string.Empty;
            await RefreshAsync();
        }
        catch (MessengerApiException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private async Task RevokeAsync()
    {
        if (SelectedLicense is null) return;
        try
        {
            await _api.RevokeLicenseAsync(SelectedLicense.Id);
            await RefreshAsync();
        }
        catch (MessengerApiException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
