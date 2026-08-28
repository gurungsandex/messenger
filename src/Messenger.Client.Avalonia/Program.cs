using Avalonia;

namespace Messenger.Client.Avalonia;

internal sealed class Program
{
    // Avalonia needs a static Main not part of the App class, and initialization needs to
    // happen before any Avalonia types are touched -- kept as a plain entry point, same shape
    // the Avalonia project templates generate.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        .WithInterFont()
        .LogToTrace();
}
