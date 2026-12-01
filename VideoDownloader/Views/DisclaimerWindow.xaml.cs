using System.Windows;
using VideoDownloader.Services;

namespace VideoDownloader.Views;

public partial class DisclaimerWindow : Window
{
    private readonly ISettingsService _settings;

    public DisclaimerWindow(ISettingsService settings)
    {
        _settings = settings;
        InitializeComponent();
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        if (DontShowAgain.IsChecked == true)
        {
            _settings.Current.ShowDisclaimerOnStartup = false;
            _settings.Save();
        }
        DialogResult = true;
    }

    private void Decline_Click(object sender, RoutedEventArgs e) =>
        DialogResult = false;
}
