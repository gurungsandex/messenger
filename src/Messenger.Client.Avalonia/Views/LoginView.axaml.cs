using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Messenger.Client.Core.ViewModels;

namespace Messenger.Client.Avalonia.Views;

/// <summary>
/// Avalonia's <c>TextBox.Text</c> (used here with <c>PasswordChar</c> set, since Avalonia has
/// no separate non-bindable password control the way WPF's <c>PasswordBox</c> is) is bindable,
/// but the same "don't let a plaintext password sit in a view model property for the window's
/// whole lifetime" reasoning from the WPF app still applies, so this reads it only at the
/// moment of submission, same as the WPF port.
/// </summary>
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
