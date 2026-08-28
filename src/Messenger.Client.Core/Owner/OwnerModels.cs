namespace Messenger.Client.Core.Owner;

/// <summary>
/// Mirrors the request/response shapes declared inline in <c>Messenger.Owner.OwnerApi</c> and
/// <c>Messenger.Owner.SupportHub</c>. Duplicated here rather than referenced directly because
/// <c>Messenger.Owner</c> is the vendor-side host project -- it pulls in EF Core/Npgsql and the
/// <c>OwnerDbContext</c> and is not something a client SDK should link against. These records
/// carry the same property names, so default <see cref="System.Text.Json"/> (de)serialization
/// round-trips against the real endpoints without any attributes.
/// </summary>
public sealed record LoginRequest(string Username, string Password, string DeviceFingerprint);

public sealed record LoginResponse(string SessionToken, Guid OperatorId, string DisplayName, DateTimeOffset ExpiresAt);

public sealed record IssueLicenseRequest(
    string Customer, int MaxSeats, long MaxFileBytes, int MaxSessionsPerUser, int MaxSessionsTotal,
    int IdleTimeoutSeconds, int GracePeriodDays, int ValidDays, List<string> Features);

public sealed record LicenseIssuedResponse(string LicenseId, string LicenseFile);

public sealed record CustomerLicenseSummary(
    Guid Id, string LicenseId, string Customer, DateTimeOffset NotBefore,
    DateTimeOffset NotAfter, bool Revoked);

public sealed record SupportMessageDto(Guid Id, string CustomerLicenseId, Guid SenderId, bool SenderIsOperator, string Body, DateTimeOffset SentAt);
