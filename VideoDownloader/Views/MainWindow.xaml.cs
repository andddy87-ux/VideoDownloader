using System.Windows;
using System.Windows.Input;
using VideoDownloader.ViewModels;

namespace VideoDownloader.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel  _vm;
    private readonly IServiceProvider _sp;

    public MainWindow(MainViewModel vm, IServiceProvider sp)
    {
        _vm = vm;
        _sp = sp;
        InitializeComponent();
        DataContext = vm;
    }

    // ── Toolbar ─────────────────────────────────────────────────────────────

    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        var win = (SettingsWindow)_sp.GetService(typeof(SettingsWindow))!;
        win.Owner = this;
        win.ShowDialog();
    }

    // ── URL bar ──────────────────────────────────────────────────────────────

    private void PasteUrl_Click(object sender, RoutedEventArgs e)
    {
        if (!Clipboard.ContainsText()) return;
        _vm.UrlText = Clipboard.GetText().Trim();
        if (_vm.FetchInfoCommand.CanExecute(null))
            _ = _vm.FetchInfoCommand.ExecuteAsync(null);
    }

    private void UrlBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (_vm.FetchInfoCommand.CanExecute(null))
            _ = _vm.FetchInfoCommand.ExecuteAsync(null);
    }

    private void UrlBox_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.Text)
            ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void UrlBox_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.Text) is not string url) return;
        _vm.UrlText = url.Trim();
        if (_vm.FetchInfoCommand.CanExecute(null))
            _ = _vm.FetchInfoCommand.ExecuteAsync(null);
    }

    // ── Playlist ─────────────────────────────────────────────────────────────

    private void OpenPlaylist_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.CurrentVideoInfo is null || !_vm.CurrentVideoInfo.IsPlaylist) return;

        var items = _vm.CurrentVideoInfo.PlaylistItems
            .Select(v => new PlaylistItemVm(v))
            .ToList();

        var win = new PlaylistWindow(_vm.CurrentVideoInfo.Title, items)
        {
            Owner = this
        };

        if (win.ShowDialog() == true)
            _vm.EnqueuePlaylistItems(win.SelectedItems);
    }
}
