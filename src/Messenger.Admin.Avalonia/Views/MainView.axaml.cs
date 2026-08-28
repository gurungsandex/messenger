using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Messenger.Client.Core.Admin.ViewModels;

namespace Messenger.Admin.Avalonia.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// The clicked button's DataContext is the TabItem's DataContext (the tab's own sub view
    /// model, e.g. UsersViewModel) via Avalonia's normal DataContext inheritance -- not this
    /// UserControl's, which is the top-level MainViewModel. Same pattern as the WPF port.
    /// </summary>
    private void CreateUser_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not StyledElement { DataContext: UsersViewModel vm }) return;

        var fields = new NewUserFields(
            NewUsername.Text ?? string.Empty,
            NewDisplayName.Text ?? string.Empty,
            NewEmail.Text,
            NewPassword.Text ?? string.Empty);

        if (vm.CreateUserCommand.CanExecute(fields))
            vm.CreateUserCommand.Execute(fields);

        NewUsername.Clear();
        NewDisplayName.Clear();
        NewEmail.Clear();
        NewPassword.Clear();
    }

    private void InstallLicense_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not StyledElement { DataContext: LicenseViewModel vm }) return;

        if (vm.InstallCommand.CanExecute(LicenseFileBox.Text))
            vm.InstallCommand.Execute(LicenseFileBox.Text);
    }
}
