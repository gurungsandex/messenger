using System.Linq;
using System.Net;
using Messenger.Contracts;
using Xunit;

namespace Messenger.Client.Core.Tests;

public class ApiClientTests
{
    private const string DeviceFingerprint = "test-device-fingerprint";

    private static string LoginResponseJson(string sessionToken) =>
        $$"""
        {
          "sessionToken": "{{sessionToken}}",
          "userId": "11111111-1111-1111-1111-111111111111",
          "displayName": "Test User",
          "expiresAt": "2030-01-01T00:00:00+00:00",
          "idleTimeoutSeconds": 900,
          "mustChangePassword": false
        }
        """;

    [Fact]
    public async Task LoginAsync_SendsDeviceFingerprint_ButNotYetSessionToken()
    {
        var handler = new FakeHttpMessageHandler(_ =>
            FakeHttpMessageHandler.Json(HttpStatusCode.OK, LoginResponseJson("tok-123")));

        using var client = new ApiClient("http://localhost", handler, DeviceFingerprint);

        await client.LoginAsync("alice", "password", CancellationToken.None);

        Assert.Single(handler.Requests);
        var loginRequest = handler.Requests[0];
        Assert.False(loginRequest.Headers.Contains("X-Session-Token"));
        Assert.Equal("tok-123", client.SessionToken);
    }

    [Fact]
    public async Task AfterLogin_SubsequentRequests_CarrySessionTokenAndDeviceFingerprintHeaders()
    {
        var handler = new FakeHttpMessageHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/api/auth/login")
                return FakeHttpMessageHandler.Json(HttpStatusCode.OK, LoginResponseJson("tok-456"));

            // /api/conversations
            return FakeHttpMessageHandler.Json(HttpStatusCode.OK, "[]");
        });

        using var client = new ApiClient("http://localhost", handler, DeviceFingerprint);
        await client.LoginAsync("alice", "password", CancellationToken.None);

        await client.GetConversationsAsync(CancellationToken.None);

        var conversationsRequest = handler.Requests.Single(r => r.RequestUri!.AbsolutePath == "/api/conversations");

        Assert.True(conversationsRequest.Headers.TryGetValues("X-Session-Token", out var tokenValues));
        Assert.Equal("tok-456", tokenValues!.Single());

        Assert.True(conversationsRequest.Headers.TryGetValues("X-Device-Fingerprint", out var fingerprintValues));
        Assert.Equal(DeviceFingerprint, fingerprintValues!.Single());
    }

    [Fact]
    public async Task LoginAsync_OnErrorResponse_ThrowsMessengerApiExceptionWithServerErrorCode()
    {
        const string errorJson = """{"code":"AUTH-101","message":"Invalid credentials","correlationId":null}""";
        var handler = new FakeHttpMessageHandler(_ =>
            FakeHttpMessageHandler.Json(HttpStatusCode.Unauthorized, errorJson));

        using var client = new ApiClient("http://localhost", handler, DeviceFingerprint);

        var ex = await Assert.ThrowsAsync<MessengerApiException>(
            () => client.LoginAsync("alice", "wrong-password", CancellationToken.None));

        Assert.Equal("AUTH-101", ex.Code);
        Assert.Equal("Invalid credentials", ex.Message);
    }

    [Fact]
    public async Task GetConversationsAsync_OnNonJsonErrorBody_FallsBackToGenericNetworkError()
    {
        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.BadGateway)
            {
                Content = new StringContent("<html>bad gateway</html>", System.Text.Encoding.UTF8, "text/html"),
            });

        using var client = new ApiClient("http://localhost", handler, DeviceFingerprint);

        var ex = await Assert.ThrowsAsync<MessengerApiException>(
            () => client.GetConversationsAsync(CancellationToken.None));

        Assert.Equal("NET-000", ex.Code);
    }
}
