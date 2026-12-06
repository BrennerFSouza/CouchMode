namespace ScreenSound.Core.Audio;

/// <summary>Identifica saídas virtuais (streaming, cabos virtuais) para a camada de cima poder escondê-las.</summary>
public static class VirtualAudioDetector
{
    private static readonly string[] NameMarkers =
        { "Steam Streaming", "Virtual", "Parsec", "VB-Audio", "Voicemeeter", "CABLE ", "Remote Audio" };

    public static bool IsVirtual(string id, string name) =>
        NameMarkers.Any(m => name.Contains(m, StringComparison.OrdinalIgnoreCase));
}
