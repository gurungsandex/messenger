using System.IO;
using Xunit;

namespace Messenger.Client.Core.Tests;

/// <summary>
/// Exercises <see cref="DeviceIdentity"/> entirely against temp directories created per test
/// (never the real %LocalAppData%/~/.local/share path) so the test suite can't pollute -- or
/// be polluted by -- the host machine's actual device id.
/// </summary>
public class DeviceIdentityTests : IDisposable
{
    private readonly string _tempRoot;

    public DeviceIdentityTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "MessengerClientCoreTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempRoot, recursive: true); } catch { /* best-effort cleanup */ }
    }

    [Fact]
    public void GetOrCreate_OnFirstUse_GeneratesAndPersistsIdToDisk()
    {
        var id = DeviceIdentity.GetOrCreate("App1", _tempRoot);

        Assert.False(string.IsNullOrWhiteSpace(id));
        var filePath = Path.Combine(_tempRoot, "App1", "device.id");
        Assert.True(File.Exists(filePath));
        Assert.Equal(id, File.ReadAllText(filePath).Trim());
    }

    [Fact]
    public void GetOrCreate_WhenFileAlreadyExists_LoadsThatIdInsteadOfGeneratingANewOne()
    {
        var directory = Path.Combine(_tempRoot, "App2");
        Directory.CreateDirectory(directory);
        const string existingId = "pre-existing-device-id-0001";
        File.WriteAllText(Path.Combine(directory, "device.id"), existingId);

        var id = DeviceIdentity.GetOrCreate("App2", _tempRoot);

        Assert.Equal(existingId, id);
    }

    [Fact]
    public void GetOrCreate_CalledTwiceForSamePath_ReturnsTheSameId()
    {
        var first = DeviceIdentity.GetOrCreate("App3", _tempRoot);
        var second = DeviceIdentity.GetOrCreate("App3", _tempRoot);

        Assert.Equal(first, second);
    }

    [Fact]
    public void GetOrCreate_DifferentAppFolderNames_ProduceIndependentIds()
    {
        var idA = DeviceIdentity.GetOrCreate("App4a", _tempRoot);
        var idB = DeviceIdentity.GetOrCreate("App4b", _tempRoot);

        Assert.NotEqual(idA, idB);
        Assert.True(File.Exists(Path.Combine(_tempRoot, "App4a", "device.id")));
        Assert.True(File.Exists(Path.Combine(_tempRoot, "App4b", "device.id")));
    }
}
