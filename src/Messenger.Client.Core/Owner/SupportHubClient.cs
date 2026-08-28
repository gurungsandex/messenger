using Microsoft.AspNetCore.SignalR.Client;

namespace Messenger.Client.Core.Owner;

/// <summary>
/// Wraps the SignalR connection to <c>/hubs/support</c> (<see cref="Messenger.Owner.SupportHub"/>
/// on the server). One conversation per customer licence id -- a vendor operator joins the
/// group for the licence it wants to help, then sends/receives in that group. Deliberately
/// minimal (no reconnection backlog, no typing indicators): this is a handful of concurrent
/// support conversations, not general chat.
/// </summary>
public sealed class SupportHubClient : IAsyncDisposable
{
    private readonly HubConnection _connection;

    public event Action<SupportMessageDto>? MessageReceived;
    public event Action<Exception?>? Closed;

    public SupportHubClient(string baseUrl, string sessionToken, string deviceFingerprint)
    {
        _connection = new HubConnectionBuilder()
            .WithUrl($"{baseUrl.TrimEnd('/')}/hubs/support", options =>
            {
                options.Headers["X-Session-Token"] = sessionToken;
                options.Headers["X-Device-Fingerprint"] = deviceFingerprint;
            })
            .WithAutomaticReconnect()
            .Build();

        _connection.On<SupportMessageDto>("OnSupportMessage", m => MessageReceived?.Invoke(m));
        _connection.Closed += ex => { Closed?.Invoke(ex); return Task.CompletedTask; };
    }

    public Task ConnectAsync(CancellationToken ct = default) => _connection.StartAsync(ct);

    public Task JoinSessionAsync(string customerLicenseId, CancellationToken ct = default)
        => _connection.InvokeAsync("JoinSession", customerLicenseId, ct);

    public Task<SupportMessageDto> SendSupportMessageAsync(string customerLicenseId, string body, CancellationToken ct = default)
        => _connection.InvokeAsync<SupportMessageDto>("SendSupportMessage", customerLicenseId, body, ct);

    public Task<IReadOnlyList<SupportMessageDto>> GetHistoryAsync(string customerLicenseId, int limit = 100, CancellationToken ct = default)
        => _connection.InvokeAsync<IReadOnlyList<SupportMessageDto>>("GetHistory", customerLicenseId, limit, ct);

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();
}
