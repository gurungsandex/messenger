using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Messenger.Client.Core.Admin.ViewModels;

namespace Messenger.Admin.Avalonia;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var baseUrl = Environment.GetEnvironmentVariable("MESSENGER_SERVER_URL") ?? "https://localhost:8443";

            desktop.MainWindow = new MainWindow
            {
                DataContext = new ShellViewModel(baseUrl)
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
