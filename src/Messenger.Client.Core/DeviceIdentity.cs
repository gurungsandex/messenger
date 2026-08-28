using System.IO;

namespace Messenger.Client.Core;

/// <summary>
/// A stable per-installation device fingerprint. The server binds every session to the
/// fingerprint it was created with (see <c>AUTH-206 SessionDeviceMismatch</c> in the server's
/// error catalogue) and requires it on every authenticated call, so this has to be generated
/// once and persisted, not regenerated per launch.
/// </summary>
/// <remarks>
/// Shared by both the Client and Admin apps, which previously carried identical copies of
/// this file. Each app keeps its own device id by passing a distinct <paramref
/// name="appFolderName"/> (Client uses "Messenger", Admin uses "Messenger.Admin") -- so the
/// on-disk path, and therefore the persisted id, is unchanged from before this class moved.
/// </remarks>
public static class DeviceIdentity
{
    private static readonly Dictionary<string, string> Cache = new();
    private static readonly object Lock = new();

    /// <summary>
    /// Returns the persisted device id for <paramref name="appFolderName"/>, generating and
    /// persisting a new one on first use. <paramref name="baseDirectory"/> defaults to
    /// %LocalAppData% (Windows) / ~/.local/share (Linux/macOS via .NET's mapping) and only
    /// needs to be overridden by tests that must not touch the real user profile.
    /// </summary>
    public static string GetOrCreate(string appFolderName = "Messenger", string? baseDirectory = null)
    {
        var directory = baseDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var filePath = Path.Combine(directory, appFolderName, "device.id");

        lock (Lock)
        {
            if (Cache.TryGetValue(filePath, out var cached))
                return cached;

            if (File.Exists(filePath))
            {
                var existing = File.ReadAllText(filePath).Trim();
                if (!string.IsNullOrEmpty(existing))
                    return Cache[filePath] = existing;
            }

            var generated = Guid.NewGuid().ToString("N");
            var parent = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
            File.WriteAllText(filePath, generated);
            return Cache[filePath] = generated;
        }
    }
}
