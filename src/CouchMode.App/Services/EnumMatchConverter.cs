using System.Globalization;
using System.Windows.Data;

namespace CouchMode.App.Services;

/// <summary>Liga um RadioButton a um valor de enum: marcado quando o valor é o do parâmetro.</summary>
public sealed class EnumMatchConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value?.ToString() == parameter as string;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Enum.Parse(targetType, (string)parameter!) : Binding.DoNothing;
}
