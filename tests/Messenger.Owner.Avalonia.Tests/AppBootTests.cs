using System.Linq;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Messenger.Owner.Avalonia.Views;
using Messenger.Client.Core.Owner.ViewModels;
using Xunit;

namespace Messenger.Owner.Avalonia.Tests;

/// <summary>
/// Minimal headless smoke coverage: proves the app boots -- window constructs, the
/// ShellViewModel's initial state is the login screen, and the DataTemplate wiring in App.axaml
/// actually materializes a <see cref="LoginView"/> for it -- without a real display or any real
/// network call (login is never attempted, so the inert base URL below is never dialed).
/// </summary>
public class AppBootTests
{
    private const string InertBaseUrl = "https://127.0.0.1:59998";

    [AvaloniaFact]
    public void ShellViewModel_starts_on_the_login_screen()
    {
        var shell = new ShellViewModel(InertBaseUrl);

        Assert.IsType<LoginViewModel>(shell.CurrentView);
    }

    [AvaloniaFact]
    public void MainWindow_boots_and_shows_the_login_view()
    {
        var window = new MainWindow
        {
            DataContext = new ShellViewModel(InertBaseUrl)
        };

        window.Show();

        var loginView = window.GetVisualDescendants().OfType<LoginView>().SingleOrDefault();
        Assert.NotNull(loginView);
    }
}
