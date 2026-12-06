namespace ScreenSound.Core.Audio;

/// <summary>Fronteira fina com o Windows. A lógica fica em <see cref="AudioService"/>.</summary>
public interface IAudioApi
{
    /// <summary>Saídas de reprodução em qualquer estado.</summary>
    IReadOnlyList<AudioDeviceInfo> QueryRenderDevices();

    /// <summary>Define o padrão do papel (Media = Console + Multimedia).</summary>
    void SetDefault(string id, AudioRole role);
}
