using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using VideoDownloader.Models;

namespace VideoDownloader.Converters;

[ValueConversion(typeof(bool), typeof(Visibility))]
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? v, Type t, object? p, CultureInfo c)
    {
        var b = v is true;
        if (Invert) b = !b;
        return b ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) =>
        v is Visibility.Visible;
}

[ValueConversion(typeof(object), typeof(Visibility))]
public sealed class NullToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? v, Type t, object? p, CultureInfo c)
    {
        var visible = v is not null;
        if (Invert) visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) =>
        DependencyProperty.UnsetValue;
}

[ValueConversion(typeof(DownloadStatus), typeof(Brush))]
public sealed class StatusToBrushConverter : IValueConverter
{
    public object Convert(object? v, Type t, object? p, CultureInfo c) =>
        v is DownloadStatus s ? s switch
        {
            DownloadStatus.Completed  => new SolidColorBrush(Color.FromRgb(34, 197, 94)),
            DownloadStatus.Error      => new SolidColorBrush(Color.FromRgb(239, 68, 68)),
            DownloadStatus.Paused     => new SolidColorBrush(Color.FromRgb(234, 179, 8)),
            DownloadStatus.Cancelled  => new SolidColorBrush(Color.FromRgb(148, 163, 184)),
            DownloadStatus.Downloading => new SolidColorBrush(Color.FromRgb(37, 99, 235)),
            DownloadStatus.Merging    => new SolidColorBrush(Color.FromRgb(147, 51, 234)),
            _                         => new SolidColorBrush(Color.FromRgb(100, 116, 139)),
        } : new SolidColorBrush(Colors.Gray);

    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) =>
        DependencyProperty.UnsetValue;
}

[ValueConversion(typeof(double), typeof(string))]
public sealed class ProgressToTextConverter : IValueConverter
{
    public object Convert(object? v, Type t, object? p, CultureInfo c) =>
        v is double d ? $"{d:F1}%" : "0%";

    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) =>
        DependencyProperty.UnsetValue;
}

[ValueConversion(typeof(string), typeof(bool))]
public sealed class NotEmptyConverter : IValueConverter
{
    public object Convert(object? v, Type t, object? p, CultureInfo c) =>
        v is string s && !string.IsNullOrEmpty(s);

    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) =>
        DependencyProperty.UnsetValue;
}
