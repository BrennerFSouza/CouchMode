using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ScreenSound.App.Services;

/// <summary>"tv" → geometria <c>Icon.tv</c> de Themes/Icons.xaml.</summary>
public sealed class IconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string key ? Application.Current.TryFindResource("Icon." + key) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
