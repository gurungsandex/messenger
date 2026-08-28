using Avalonia.Controls;
using Avalonia.Interactivity;
using Messenger.Client.Core.ViewModels;

namespace Messenger.Client.Avalonia.Views;

public partial class ChangePasswordView : UserControl
{
    public ChangePasswordView()
    {
        InitializeComponent();
    }

    private void Submit_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ChangePasswordViewModel vm) return;

        var fields = new ChangePasswordFields(
            CurrentPasswordBox.Text ?? string.Empty,
            NewPasswordBox.Text ?? string.Empty,
            ConfirmPasswordBox.Text ?? string.Empty);

        if (vm.SubmitCommand.CanExecute(fields))
            vm.SubmitCommand.Execute(fields);
    }
}
