using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Messenger.Client.Core.Owner.ViewModels;

/// <summary>
/// Minimal support-chat view against <c>SupportHub</c>: type a customer licence id, join that
/// conversation, see history, send/receive messages. Deliberately basic per the plan -- no
/// conversation list, no typing indicators, no attachments -- a vendor operator handles one
/// ticket at a time here.
/// </summary>
public sealed class SupportViewModel : ObservableObject, IAsyncDisposable
{
    private readonly OwnerApiClient _api;
    private readonly string _baseUrl;
    private SupportHubClient? _hub;

    private string _licenseId = string.Empty;
    private string _messageText = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isJoined;

    public SupportViewModel(OwnerApiClient api, string baseUrl)
    {
        _api = api;
        _baseUrl = baseUrl;

        JoinCommand = new AsyncRelayCommand(JoinAsync, () => !string.IsNullOrWhiteSpace(LicenseId));
        SendCommand = new AsyncRelayCommand(SendAsync, () => IsJoined && !string.IsNullOrWhiteSpace(MessageText));
    }

    public ObservableCollection<SupportMessageDto> Messages { get; } = [];

    public string LicenseId
    {
        get => _licenseId;
        set
        {
            if (SetProperty(ref _licenseId, value))
                ((AsyncRelayCommand)JoinCommand).NotifyCanExecuteChanged();
        }
    }

    public string MessageText
    {
        get => _messageText;
        set
        {
            if (SetProperty(ref _messageText, value))
                ((AsyncRelayCommand)SendCommand).NotifyCanExecuteChanged();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsJoined
    {
        get => _isJoined;
        private set
        {
            if (SetProperty(ref _isJoined, value))
                ((AsyncRelayCommand)SendCommand).NotifyCanExecuteChanged();
        }
    }

    public IAsyncRelayCommand JoinCommand { get; }
    public IAsyncRelayCommand SendCommand { get; }

    private async Task JoinAsync()
    {
        if (string.IsNullOrWhiteSpace(LicenseId)) return;

        try
        {
            if (_hub is null)
            {
                _hub = new SupportHubClient(_baseUrl, _api.SessionToken!, _api.DeviceFingerprint);
                _hub.MessageReceived += OnMessageReceived;
                _hub.Closed += ex => StatusMessage = ex is null ? "Disconnected." : $"Connection lost: {ex.Message}";
                await _hub.ConnectAsync();
            }

            await _hub.JoinSessionAsync(LicenseId);
            var history = await _hub.GetHistoryAsync(LicenseId);

            Messages.Clear();
            foreach (var m in history.Reverse()) Messages.Add(m);

            IsJoined = true;
            StatusMessage = $"Joined support session for {LicenseId}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Could not join: {ex.Message}";
        }
    }

    private async Task SendAsync()
    {
        if (_hub is null || string.IsNullOrWhiteSpace(MessageText)) return;

        var body = MessageText;
        MessageText = string.Empty;
        try
        {
            await _hub.SendSupportMessageAsync(LicenseId, body);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Send failed: {ex.Message}";
        }
    }

    private void OnMessageReceived(SupportMessageDto message)
    {
        if (message.CustomerLicenseId == LicenseId)
            Messages.Add(message);
    }

    public async ValueTask DisposeAsync()
    {
        if (_hub is not null) await _hub.DisposeAsync();
    }
}
