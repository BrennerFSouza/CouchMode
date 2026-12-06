namespace ScreenSound.Core.Displays;

/// <summary>Retângulo de uma tela no espaço virtual do Windows (origem da principal em 0,0).</summary>
public readonly record struct ScreenRect(int X, int Y, int Width, int Height);

public static class DisplayLayout
{
    /// <summary>Posição para uma tela nova de largura <paramref name="newWidth"/> ficar encostada à esquerda de todas as existentes, com o topo na origem da principal.</summary>
    public static (int X, int Y) PlaceLeftOfAll(IEnumerable<ScreenRect> existing, int newWidth) =>
        (existing.Min(r => r.X) - newWidth, 0);
}
