using System.Net.Http;
using System.Net.Http.Json;

namespace Messenger.Client.Core.Owner;

/// <summary>
/// Thin HttpClient wrapper for the owner-tier REST surface in <c>OwnerApi.cs</c>. Auth is the
/// same bearer-session-plus-device-fingerprint scheme the customer server uses
/// (<c>X-Session-Token</c> / <c>X-Device-Fingerprint</c>), but it is validated against a
/// completely separate database (<c>OwnerDbContext</c>) via <c>OwnerAuthService</c>/
/// <c>OwnerAuthFilter</c> -- an owner operator session is never checked against, or reachable
/// from, a customer deployment, and vice versa. Every method here maps 1:1 onto an endpoint
/// mapped in <c>OwnerApi.MapOwnerAuth</c>/<c>MapOwnerApi</c>.
/// </summary>
public sealed class OwnerApiClient : IDisposable
{
    private readonly HttpClient _http;

    public string? SessionToken { get; private set; }
    public Guid OperatorId { get; private set; }
    public string? DisplayName { get; private set; }
    public string DeviceFingerprint { get; } = DeviceIdentity.GetOrCreate("Messenger.Owner");

    public OwnerApiClient(string baseUrl)
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl) };
    }

    public async Task<LoginResponse> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("/api/owner/auth/login",
            new LoginRequest(username, password, DeviceFingerprint), ct);

        if (!response.IsSuccessStatusCode)
            throw new MessengerApiException(await ReadErrorAsync(response, ct));

        var body = (await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: ct))!;
        SessionToken = body.SessionToken;
        OperatorId = body.OperatorId;
        DisplayName = body.DisplayName;
        ApplyAuthHeaders();
        return body;
    }

    // ---- Licences --------------------------------------------------------------------------

    public Task<List<CustomerLicenseSummary>> GetLicensesAsync(CancellationToken ct = default)
        => GetAsync<List<CustomerLicenseSummary>>("/api/owner/licenses", ct);

    public async Task<LicenseIssuedResponse> IssueLicenseAsync(IssueLicenseRequest request, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("/api/owner/licenses", request, ct);
        if (!response.IsSuccessStatusCode)
            throw new MessengerApiException(await ReadErrorAsync(response, ct));
        return (await response.Content.ReadFromJsonAsync<LicenseIssuedResponse>(cancellationToken: ct))!;
    }

    public async Task RevokeLicenseAsync(Guid id, CancellationToken ct = default)
    {
        var response = await _http.PostAsync($"/api/owner/licenses/{id}/revoke", null, ct);
        if (!response.IsSuccessStatusCode)
            throw new MessengerApiException(await ReadErrorAsync(response, ct));
    }

    // ---- Plumbing --------------------------------------------------------------------------

    private async Task<T> GetAsync<T>(string url, CancellationToken ct)
    {
        var response = await _http.GetAsync(url, ct);
        if (!response.IsSuccessStatusCode)
            throw new MessengerApiException(await ReadErrorAsync(response, ct));
        return (await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct))!;
    }

    private void ApplyAuthHeaders()
    {
        _http.DefaultRequestHeaders.Remove("X-Session-Token");
        _http.DefaultRequestHeaders.Remove("X-Device-Fingerprint");
        _http.DefaultRequestHeaders.Add("X-Session-Token", SessionToken);
        _http.DefaultRequestHeaders.Add("X-Device-Fingerprint", DeviceFingerprint);
    }

    private static async Task<Messenger.Contracts.ErrorDto> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<Messenger.Contracts.ErrorDto>(cancellationToken: ct);
            if (error is not null) return error;
        }
        catch
        {
            // A non-ErrorDto error body (a proxy's HTML error page, for instance) must not
            // crash the client trying to parse it as JSON.
        }

        return new Messenger.Contracts.ErrorDto("NET-000", $"Request failed with status {(int)response.StatusCode}.", null);
    }

    public void Dispose() => _http.Dispose();
}
