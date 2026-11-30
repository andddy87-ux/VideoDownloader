using System.Collections.ObjectModel;
using System.Windows;
using VideoDownloader.ViewModels;

namespace VideoDownloader.Views;

public partial class PlaylistWindow : Window
{
    public string Title2 { get; }
    public ObservableCollection<PlaylistItemVm> Items { get; }

    public PlaylistWindow(string title, IEnumerable<PlaylistItemVm> items)
    {
        Title2 = title;
        Items  = new ObservableCollection<PlaylistItemVm>(items);
        InitializeComponent();
        DataContext = this;
        UpdateCount();
    }

    public IEnumerable<PlaylistItemVm> SelectedItems =>
        Items.Where(i => i.IsSelected);

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var i in Items) i.IsSelected = true;
        UpdateCount();
    }

    private void SelectNone_Click(object sender, RoutedEventArgs e)
    {
        foreach (var i in Items) i.IsSelected = false;
        UpdateCount();
    }

    private void Download_Click(object sender, RoutedEventArgs e) =>
        DialogResult = true;

    private void Cancel_Click(object sender, RoutedEventArgs e) =>
        DialogResult = false;

    private void UpdateCount() =>
        CountLabel.Text = $"Выбрано: {Items.Count(i => i.IsSelected)} / {Items.Count}";
}
