using System.Windows;
using VideoDownloader.ViewModels;

namespace VideoDownloader.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }

    private void Save_Click(object sender, RoutedEventArgs e)   => DialogResult = true;
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
