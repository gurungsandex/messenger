using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Messenger.Client.Core.ViewModels;

namespace Messenger.Client.Avalonia.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
    }

    private void MessageBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel vm) return;
        if (vm.SendMessageCommand.CanExecute(null))
            vm.SendMessageCommand.Execute(null);
    }

    private void UserSearchBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel vm) return;
        if (vm.SearchUsersCommand.CanExecute(null))
            vm.SearchUsersCommand.Execute(null);
    }

    /// <summary>
    /// WPF's <c>Microsoft.Win32.OpenFileDialog</c> has no cross-platform equivalent -- Avalonia
    /// replaces it with the async <see cref="IStorageProvider"/> reached off the top-level
    /// window, which is the supported way to show native file pickers on Windows and macOS
    /// alike.
    /// </summary>
    private async void AttachFile_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Attach a file",
            AllowMultiple = false
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (path is null) return;

        if (vm.AttachFileCommand.CanExecute(path))
            vm.AttachFileCommand.Execute(path);
    }
}
