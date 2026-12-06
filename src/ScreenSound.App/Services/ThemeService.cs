using Microsoft.Win32;

namespace ScreenSound.App.Services;

public enum AppTheme { Light, Dark }

public static class ThemeService
{
    /// <summary>Valor de <c>AppsUseLightTheme</c>: 0 = escuro; qualquer outra coisa (inclusive ausente) = claro.</summary>
    public static AppTheme FromRegistryValue(object? value) => value is int and 0 ? AppTheme.Dark : AppTheme.Light;

    public static AppTheme Current()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return FromRegistryValue(key?.GetValue("AppsUseLightTheme"));
    }
}
