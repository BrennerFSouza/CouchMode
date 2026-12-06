using CouchMode.App.Services;

namespace CouchMode.App.Tests;

public class ThemeServiceTests
{
    [Theory]
    [InlineData(1, AppTheme.Light)]
    [InlineData(0, AppTheme.Dark)]
    [InlineData(null, AppTheme.Light)]      // sem o valor no registro: claro
    [InlineData("lixo", AppTheme.Light)]
    public void Registry_value_decides_the_theme(object? value, AppTheme expected)
    {
        Assert.Equal(expected, ThemeService.FromRegistryValue(value));
    }
}
