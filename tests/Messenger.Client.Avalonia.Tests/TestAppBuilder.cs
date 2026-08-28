using Avalonia;
using Avalonia.Headless;
using Messenger.Client.Avalonia;
using Messenger.Client.Avalonia.Tests;

[assembly: AvaloniaTestApplication(typeof(TestAppBuilder))]

namespace Messenger.Client.Avalonia.Tests;

/// <summary>
/// Wires up the real <see cref="App"/> (same DataTemplates, same Fluent theme) against
/// Avalonia's headless rendering platform instead of a real window server, so
/// <c>[AvaloniaFact]</c> tests in this assembly can construct and show windows without a
/// display -- the only way to exercise Avalonia startup/binding wiring in this non-interactive,
/// no-GUI environment.
/// </summary>
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
