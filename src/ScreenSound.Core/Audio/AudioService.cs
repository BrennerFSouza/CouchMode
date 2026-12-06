namespace ScreenSound.Core.Audio;

public class AudioDeviceNotFoundException(string id) : Exception($"Saída de áudio não encontrada: {id}");

public class AudioService(IAudioApi api)
{
    public IReadOnlyList<AudioDeviceInfo> List(bool includeVirtual = false, bool includeInactive = false) =>
        api.QueryRenderDevices()
            .Where(d => (includeVirtual || !d.IsVirtual)
                        && (includeInactive || d.State == AudioDeviceState.Active))
            .ToList();

    /// <summary>Procura em qualquer estado (a etapa de modos usa para esperar a saída da TV ficar Active).</summary>
    public AudioDeviceInfo? Find(string id) => api.QueryRenderDevices().FirstOrDefault(d => d.Id == id);

    public AudioDefaults GetDefaults()
    {
        var all = api.QueryRenderDevices();
        return new AudioDefaults(
            all.FirstOrDefault(d => d.IsDefault)?.Id,
            all.FirstOrDefault(d => d.IsDefaultCommunications)?.Id);
    }

    /// <summary>Troca o padrão de mídia (e o de comunicação, se pedido). Devolve os padrões anteriores.</summary>
    public AudioDefaults SetDefault(string id, bool includeCommunications = false)
    {
        var all = api.QueryRenderDevices();
        var target = all.FirstOrDefault(d => d.Id == id) ?? throw new AudioDeviceNotFoundException(id);
        if (target.State != AudioDeviceState.Active)
            throw new InvalidOperationException($"A saída de áudio não está ativa ({target.State}): {target.Name}");

        var previous = GetDefaults();
        if (!target.IsDefault) api.SetDefault(id, AudioRole.Media);
        if (includeCommunications && !target.IsDefaultCommunications)
            api.SetDefault(id, AudioRole.Communications);
        return previous;
    }

    /// <summary>Restaura os padrões; ignora, sem lançar, o que sumiu ou não está ativo.</summary>
    public RestoreResult Restore(AudioDefaults previous) =>
        new(RestoreRole(previous.MediaId, AudioRole.Media),
            RestoreRole(previous.CommunicationsId, AudioRole.Communications));

    private bool RestoreRole(string? id, AudioRole role)
    {
        if (id is null) return false;
        var d = Find(id);
        if (d is null || d.State != AudioDeviceState.Active) return false;
        var already = role == AudioRole.Media ? d.IsDefault : d.IsDefaultCommunications;
        if (!already) api.SetDefault(id, role);
        return true;
    }
}
