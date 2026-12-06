namespace ScreenSound.Core.Audio;

public enum AudioDeviceState { Active, Disabled, NotPresent, Unplugged }

/// <param name="Id">Identificador do endpoint (estável entre execuções).</param>
/// <param name="IsDefault">Padrão de mídia (Console/Multimedia).</param>
/// <param name="IsDefaultCommunications">Padrão de comunicação.</param>
public sealed record AudioDeviceInfo(
    string Id, string Name, AudioDeviceState State,
    bool IsDefault, bool IsDefaultCommunications, bool IsVirtual);

/// <summary>Instantâneo dos padrões de reprodução, para restaurar depois.</summary>
public sealed record AudioDefaults(string? MediaId, string? CommunicationsId);

public sealed record RestoreResult(bool MediaRestored, bool CommunicationsRestored);

public enum AudioRole { Media, Communications }
