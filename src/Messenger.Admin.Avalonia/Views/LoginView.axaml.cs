using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Messenger.Client.Core.Admin.ViewModels;

namespace Messenger.Admin.Avalonia.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
    }

    private void SignIn_Click(object? sender, RoutedEventArgs e) => Submit();

    private void PasswordBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Submit();
    }

    private void Submit()
    {
        if (DataContext is not LoginViewModel vm) return;
        var parameter = new PasswordContainer(PasswordBox.Text ?? string.Empty);
        if (vm.LoginCommand.CanExecute(parameter))
            vm.LoginCommand.Execute(parameter);
    }
}
