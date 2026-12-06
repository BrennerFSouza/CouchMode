using CouchMode.Core.Audio;
using CouchMode.Core.Displays;

namespace CouchMode.Core.Modes;

/// <summary>
/// Aplica um modo combinando os núcleos de telas e áudio. Sem rollback: se algo falha no meio,
/// o resultado diz o que já foi feito. O áudio anterior fica em state.json para o Modo normal restaurar.
/// </summary>
public class ModeService(
    DisplayService displays, AudioService audio, ModeStateStore stateStore, IDelay delay, ModeOptions options)
{
    /// <summary>Opções vigentes; a janela de configurações as troca sem reiniciar o app.</summary>
    public ModeOptions Options { get; set; } = options;

    public async Task<ModeResult> ApplyAsync(Mode mode, CancellationToken ct = default, IProgress<ModeStep>? progress = null)
    {
        var steps = new List<ModeStep>();
        void Step(ModeStepKind kind, string text)
        {
            var s = new ModeStep(kind, text);
            steps.Add(s);
            progress?.Report(s);
        }
        ModeResult Result(ModeStatus st, ModeReason reason, string msg) => new(st, reason, msg, steps);

        var state = stateStore.Load();
        var before = await Task.Run(audio.GetDefaults, CancellationToken.None);
        var changed = false;

        try
        {
            // 1) telas (valida tudo antes de mexer)
            List<(DisplayRule Rule, DisplayInfo Display)> resolved;
            string? primaryId;
            try { (resolved, primaryId) = await Task.Run(() => ResolveDisplays(mode), CancellationToken.None); }
            catch (DisplayNotFoundException e) { return Result(ModeStatus.Error, ModeReason.DisplayNotFound, e.Message); }

            if (resolved.Count > 0 || primaryId is not null)
            {
                Step(ModeStepKind.ApplyingDisplays, "Aplicando telas");
                try { changed |= await Task.Run(() => ApplyDisplays(resolved, primaryId), CancellationToken.None); }
                catch (Exception e) when (e is InvalidOperationException or DisplayNotFoundException
                                              or System.ComponentModel.Win32Exception)
                { return Result(ModeStatus.Error, ModeReason.DisplayFailed, e.Message); }
            }

            // 2) áudio
            var warning = ModeReason.None;
            var message = "Modo aplicado.";
            switch (mode.Audio.Kind)
            {
                case AudioTargetKind.Device:
                    var target = mode.Audio;
                    // a tela já foi ativada: guarda o áudio original antes de esperar, para o Modo normal
                    // ainda funcionar se a espera estourar ou for cancelada
                    var remembered = state.RememberedAudio ?? (before.MediaId == target.DeviceId ? null : before);
                    stateStore.Save(new ModeState(state.ActiveModeId, remembered));
                    var found = await WaitForDevice(target, steps, progress, ct);
                    if (found is null)
                    {
                        return Result(ModeStatus.WaitingTimedOut, ModeReason.AudioDeviceNotAppeared,
                            $"A saída de áudio '{target.DeviceName ?? target.DeviceId}' não apareceu a tempo.");
                    }
                    Step(ModeStepKind.SwitchingAudio, $"Trocando o áudio para {found.Name}");
                    try { await Task.Run(() => audio.SetDefault(found.Id, Options.ChangeCommunications), CancellationToken.None); }
                    catch (Exception e) when (e is InvalidOperationException or AudioDeviceNotFoundException
                                                  or System.Runtime.InteropServices.COMException)
                    {
                        stateStore.Save(new ModeState(state.ActiveModeId, remembered));
                        return Result(ModeStatus.Error, ModeReason.AudioFailed, e.Message);
                    }
                    state = new ModeState(mode.Id, remembered);
                    break;

                case AudioTargetKind.Previous:
                    Step(ModeStepKind.RestoringAudio, "Restaurando o áudio anterior");
                    var restoredMedia = state.RememberedAudio is { } prev
                        && (await Task.Run(() => audio.Restore(prev), CancellationToken.None)).MediaRestored;
                    if (!restoredMedia)
                    {
                        var fb = mode.Audio.FallbackDeviceId is { } fid ? audio.Find(fid) : null;
                        if (fb is { State: AudioDeviceState.Active })
                            await Task.Run(() => audio.SetDefault(fb.Id), CancellationToken.None);
                        else
                        {
                            warning = ModeReason.NoAudioToRestore;
                            message = "Não havia áudio anterior para restaurar; o áudio não foi alterado.";
                        }
                    }
                    state = new ModeState(mode.Id, null);
                    break;

                default:
                    state = state with { ActiveModeId = mode.Id };
                    break;
            }
            stateStore.Save(state);

            var after = await Task.Run(audio.GetDefaults, CancellationToken.None);
            changed |= after != before;
            Step(ModeStepKind.Done, "Concluído");
            return changed
                ? Result(ModeStatus.Applied, warning, message)
                : Result(ModeStatus.AlreadyApplied, warning, warning == ModeReason.None ? "O modo já estava aplicado." : message);
        }
        catch (OperationCanceledException)
        {
            return Result(ModeStatus.Cancelled, ModeReason.None, "Cancelado.");
        }
    }

    private (List<(DisplayRule, DisplayInfo)>, string?) ResolveDisplays(Mode mode)
    {
        var all = displays.List(includeVirtual: true);
        DisplayInfo Resolve(string id, string name) =>
            all.FirstOrDefault(d => d.Id == id)
            ?? all.Where(d => d.Name == name).Take(2).ToList() switch { [var one] => one, _ => throw new DisplayNotFoundException(name) };

        var list = mode.Displays.Where(r => r.Action != DisplayAction.Keep)
            .Select(r => (r, Resolve(r.DisplayId, r.DisplayName))).ToList();
        var primary = mode.PrimaryDisplayId is null ? null
            : Resolve(mode.PrimaryDisplayId,
                mode.Displays.FirstOrDefault(r => r.DisplayId == mode.PrimaryDisplayId)?.DisplayName ?? mode.PrimaryDisplayId).Id;
        return (list, primary);
    }

    /// <summary>Ligar, depois principal, depois desligar (desligar a principal antiga exige outra tela ativa).</summary>
    private bool ApplyDisplays(List<(DisplayRule Rule, DisplayInfo Display)> rules, string? primaryId)
    {
        var changed = false;
        foreach (var (rule, d) in rules.Where(x => x.Rule.Action == DisplayAction.On))
        {
            changed |= !d.IsActive;
            displays.Activate(d.Id);
        }
        if (primaryId is not null)
        {
            var cur = displays.List(includeVirtual: true).First(x => x.Id == primaryId);
            changed |= !cur.IsPrimary;
            displays.SetPrimary(primaryId);
        }
        foreach (var (rule, d) in rules.Where(x => x.Rule.Action == DisplayAction.Off))
        {
            changed |= d.IsActive;
            displays.Deactivate(d.Id);
        }
        return changed;
    }

    /// <summary>Espera a saída ficar Active (por Id; senão por nome). Conta o tempo pelas esperas feitas.</summary>
    private async Task<AudioDeviceInfo?> WaitForDevice(
        AudioTarget target, List<ModeStep> steps, IProgress<ModeStep>? progress, CancellationToken ct)
    {
        var waited = TimeSpan.Zero;
        var announced = false;
        while (true)
        {
            var found = await Task.Run(() => FindActive(target), CancellationToken.None);
            if (found is not null) return found;
            if (waited >= Options.Timeout) return null;
            if (!announced)
            {
                announced = true;
                var s = new ModeStep(ModeStepKind.WaitingForAudio, "Aguardando a saída de áudio aparecer");
                steps.Add(s); progress?.Report(s);
            }
            await delay.Delay(Options.Interval, ct);
            waited += Options.Interval;
        }
    }

    private AudioDeviceInfo? FindActive(AudioTarget t)
    {
        if (t.DeviceId is not null && audio.Find(t.DeviceId) is { State: AudioDeviceState.Active } byId) return byId;
        if (t.DeviceName is null) return null;
        var all = audio.List(includeVirtual: true);
        var byName = all.Where(d => d.Name == t.DeviceName).Take(2).ToList();
        if (byName.Count == 0)
        {
            // o Windows acrescenta o driver ao nome ("Panasonic-TV (NVIDIA High Definition Audio)")
            byName = all.Where(d => d.Name.StartsWith(t.DeviceName + " (", StringComparison.Ordinal)).Take(2).ToList();
        }
        return byName.Count == 1 ? byName[0] : null;
    }
}
