using ScreenSound.Core.Displays;

namespace ScreenSound.Core.Tests;

public class DisplayLayoutTests
{
    [Fact]
    public void Nova_tela_fica_encostada_na_esquerda_da_principal()
    {
        var existing = new[] { new ScreenRect(0, 0, 2560, 1440) };

        var (x, y) = DisplayLayout.PlaceLeftOfAll(existing, newWidth: 3840);

        Assert.Equal(-3840, x);
        Assert.Equal(0, y);
    }

    [Fact]
    public void Nova_tela_fica_a_esquerda_da_que_ja_esta_mais_a_esquerda()
    {
        var existing = new[]
        {
            new ScreenRect(0, 0, 2560, 1440),
            new ScreenRect(-1920, 0, 1920, 1080),
        };

        var (x, _) = DisplayLayout.PlaceLeftOfAll(existing, newWidth: 3840);

        Assert.Equal(-1920 - 3840, x);
    }

    [Fact]
    public void Topo_alinha_com_a_origem_da_principal()
    {
        var existing = new[] { new ScreenRect(0, 0, 2560, 1440), new ScreenRect(2560, -300, 1920, 1080) };

        var (_, y) = DisplayLayout.PlaceLeftOfAll(existing, newWidth: 1920);

        Assert.Equal(0, y);
    }
}
