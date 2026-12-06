namespace ScreenSound.App.Services;

public readonly record struct Box(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;
    public double Bottom => Top + Height;
    public double CenterX => Left + Width / 2;
    public double CenterY => Top + Height / 2;
}

/// <summary>Onde abrir o painel: junto da barra de tarefas, na borda em que ela estiver, dentro da área útil.</summary>
public static class TrayPlacement
{
    public static (double X, double Y) Position(Box icon, Box monitor, Box work, double width, double height, double gap)
    {
        double Clamp(double v, double min, double max) => Math.Max(min, Math.Min(v, max));
        double AlongX() => Clamp(icon.CenterX - width / 2, work.Left + gap, work.Right - width - gap);
        double AlongY() => Clamp(icon.CenterY - height / 2, work.Top + gap, work.Bottom - height - gap);

        if (work.Top > monitor.Top) return (AlongX(), work.Top + gap);                       // barra em cima
        if (work.Left > monitor.Left) return (work.Left + gap, AlongY());                    // barra à esquerda
        if (work.Right < monitor.Right) return (work.Right - width - gap, AlongY());         // barra à direita
        return (AlongX(), work.Bottom - height - gap);                                       // embaixo (ou oculta)
    }
}
