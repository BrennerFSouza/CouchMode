using ScreenSound.App.Services;

namespace ScreenSound.App.Tests;

public class TrayPlacementTests
{
    // monitor 1920x1080; área útil descontando a barra
    private static readonly Box Monitor = new(0, 0, 1920, 1080);
    private const double W = 380, H = 520, Gap = 8;

    [Fact]
    public void Taskbar_at_the_bottom_puts_the_panel_above_the_icon_clamped_to_the_right_edge()
    {
        var work = new Box(0, 0, 1920, 1032);          // barra de 48 embaixo
        var icon = new Box(1800, 1040, 24, 32);
        var (x, y) = TrayPlacement.Position(icon, Monitor, work, W, H, Gap);
        Assert.Equal(work.Bottom - H - Gap, y);
        Assert.Equal(work.Right - W - Gap, x);          // não passa da borda direita
    }

    [Fact]
    public void Taskbar_at_the_top_puts_the_panel_below_the_icon()
    {
        var work = new Box(0, 48, 1920, 1032);
        var icon = new Box(1000, 8, 24, 32);
        var (x, y) = TrayPlacement.Position(icon, Monitor, work, W, H, Gap);
        Assert.Equal(work.Top + Gap, y);
        Assert.Equal(1012 - W / 2, x);                  // centrado no ícone
    }

    [Fact]
    public void Taskbar_on_the_left_or_right_puts_the_panel_beside_it()
    {
        var left = new Box(48, 0, 1872, 1080);
        var (xl, yl) = TrayPlacement.Position(new Box(8, 1000, 32, 24), Monitor, left, W, H, Gap);
        Assert.Equal(left.Left + Gap, xl);
        Assert.Equal(left.Bottom - H - Gap, yl);        // não passa da borda de baixo

        var right = new Box(0, 0, 1872, 1080);
        var (xr, yr) = TrayPlacement.Position(new Box(1880, 1000, 32, 24), Monitor, right, W, H, Gap);
        Assert.Equal(right.Right - W - Gap, xr);
        Assert.Equal(right.Bottom - H - Gap, yr);
    }
}
