namespace ScreenSound.Core.Displays;

/// <summary>Identifica telas virtuais (Parsec, Virtual Desktop) para a camada de cima poder escondê-las.</summary>
public static class VirtualDisplayDetector
{
    private static readonly string[] PathMarkers = { "DISPLAY#PSCCDD", "DISPLAY#VDD" };
    private static readonly string[] NameMarkers = { "Parsec", "Virtual" };

    public static bool IsVirtual(string devicePath, string name) =>
        PathMarkers.Any(m => devicePath.Contains(m, StringComparison.OrdinalIgnoreCase))
        || NameMarkers.Any(m => name.Contains(m, StringComparison.OrdinalIgnoreCase));
}
