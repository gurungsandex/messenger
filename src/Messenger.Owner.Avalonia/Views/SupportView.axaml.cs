using Avalonia.Controls;
using Avalonia.Input;
using Messenger.Client.Core.Owner.ViewModels;

namespace Messenger.Owner.Avalonia.Views;

public partial class SupportView : UserControl
{
    public SupportView()
    {
        InitializeComponent();
    }

    private void MessageBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (DataContext is not SupportViewModel vm) return;
        if (vm.SendCommand.CanExecute(null))
            vm.SendCommand.Execute(null);
    }
}
