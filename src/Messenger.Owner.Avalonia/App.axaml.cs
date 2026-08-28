using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Messenger.Client.Core.Owner.ViewModels;

namespace Messenger.Owner.Avalonia;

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
            var baseUrl = Environment.GetEnvironmentVariable("MESSENGER_OWNER_SERVER_URL") ?? "https://localhost:8543";

            desktop.MainWindow = new MainWindow
            {
                DataContext = new ShellViewModel(baseUrl)
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
