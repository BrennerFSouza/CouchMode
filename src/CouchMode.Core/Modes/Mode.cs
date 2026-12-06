using CouchMode.Core.Audio;

namespace CouchMode.Core.Modes;

public enum DisplayAction { Keep, On, Off }

/// <param name="DisplayId">Caminho do dispositivo do monitor (estável).</param>
/// <param name="DisplayName">Nome salvo: exibição e reserva se o Id mudar.</param>
public sealed record DisplayRule(string DisplayId, string DisplayName, DisplayAction Action);

/// <summary>Keep = não mexe no áudio; Previous = restaura o lembrado; Device = usa uma saída.</summary>
public enum AudioTargetKind { Keep, Previous, Device }

/// <param name="FallbackDeviceId">Usada em Previous quando não há áudio lembrado ou ele sumiu.</param>
public sealed record AudioTarget(
    AudioTargetKind Kind, string? DeviceId = null, string? DeviceName = null, string? FallbackDeviceId = null);

public sealed record Mode(
    string Id, string Name, IReadOnlyList<DisplayRule> Displays, string? PrimaryDisplayId, AudioTarget Audio);

/// <summary>Opções globais de aplicação (não são por modo).</summary>
public sealed record ModeOptions(
    bool ChangeCommunications = false,
    TimeSpan? WaitTimeout = null,
    TimeSpan? WaitInterval = null,
    bool ShowHiddenDevices = false,
    bool Notify = true)
{
    public TimeSpan Timeout => WaitTimeout ?? TimeSpan.FromSeconds(30);
    public TimeSpan Interval => WaitInterval ?? TimeSpan.FromMilliseconds(500);
}

public sealed record ModeSettings(IReadOnlyList<Mode> Modes, ModeOptions Options);

/// <summary>Estado persistido: modo ativo e o áudio a restaurar.</summary>
public sealed record ModeState(string? ActiveModeId = null, AudioDefaults? RememberedAudio = null);
