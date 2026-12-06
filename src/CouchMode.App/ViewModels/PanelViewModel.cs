using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.InteropServices;
using CouchMode.Core.Audio;
using CouchMode.Core.Displays;
using CouchMode.Core.Modes;

namespace CouchMode.App.ViewModels;

public enum PanelState { Idle, Applying, WaitingAudio, Error }

public class PanelViewModel(
    DisplayService displays, AudioService audio, ModeService modeService, ModeStateStore stateStore,
    IReadOnlyList<Mode> modes) : Observable
{
    public ObservableCollection<ModeCard> Modes { get; } = [];
    public ObservableCollection<DisplayItem> Displays { get; } = [];
    public ObservableCollection<AudioItem> Outputs { get; } = [];

    private IReadOnlyList<Mode> _modes = modes;
    public bool HasNoModes => _modes.Count == 0;

    /// <summary>Passa a usar modos e opções recém-salvos, sem reiniciar o app.</summary>
    public async Task ApplySettingsAsync(ModeSettings settings)
    {
        _modes = settings.Modes;
        modeService.Options = settings.Options;
        _missing = [];
        await RefreshAsync();
        Rebuild();
        Raise(nameof(HasNoModes));
    }

    private PanelState _state;
    public PanelState State { get => _state; private set { if (Set(ref _state, value)) { Rebuild(); Raise(nameof(IsBusy)); Raise(nameof(IsNotBusy)); Raise(nameof(ShowError)); Raise(nameof(ShowWaiting)); } } }
    public bool IsNotBusy => !IsBusy;
    public bool ShowError => State == PanelState.Error;
    public bool ShowWaiting => State == PanelState.WaitingAudio;
    public bool IsBusy => State is PanelState.Applying or PanelState.WaitingAudio;

    private string? _waitingAudioName;
    public string? WaitingAudioName { get => _waitingAudioName; private set => Set(ref _waitingAudioName, value); }

    private string? _errorTitle;
    public string? ErrorTitle { get => _errorTitle; private set => Set(ref _errorTitle, value); }

    private string? _errorMessage;
    public string? ErrorMessage { get => _errorMessage; private set => Set(ref _errorMessage, value); }

    /// <summary>Disparado ao terminar de aplicar um modo, qualquer que seja o resultado.</summary>
    public event Action<Mode, ModeResult>? ModeApplied;

    private IReadOnlyList<DisplayInfo> _displays = [];
    private IReadOnlyList<AudioDeviceInfo> _outputs = [];
    private ModeState _modeState = new();
    private string? _pendingModeId;
    private string? _lastModeId;
    private List<DisplayRule> _missing = [];

    public async Task RefreshAsync()
    {
        var (ds, os, st) = await Task.Run(() => (
            displays.List(modeService.Options.ShowHiddenDevices),
            audio.List(modeService.Options.ShowHiddenDevices),
            stateStore.Load()));
        var unchanged = Displays.Count > 0 && ds.SequenceEqual(_displays) && os.SequenceEqual(_outputs) && st == _modeState;
        (_displays, _outputs, _modeState) = (ds, os, st);
        if (!unchanged) Rebuild();
    }

    public async Task ApplyModeAsync(string modeId)
    {
        if (IsBusy || _modes.FirstOrDefault(m => m.Id == modeId) is not { } mode) return;
        _lastModeId = modeId;
        _pendingModeId = modeId;
        _missing = [];
        ErrorTitle = ErrorMessage = null;
        WaitingAudioName = null;
        State = PanelState.Applying;

        var progress = new SyncProgress(step =>
        {
            if (step.Kind != ModeStepKind.WaitingForAudio) return;
            WaitingAudioName = mode.Audio.DeviceName ?? mode.Audio.DeviceId;
            State = PanelState.WaitingAudio;
        });
        var result = await modeService.ApplyAsync(mode, default, progress);

        _pendingModeId = null;
        WaitingAudioName = null;
        await RefreshAsync();
        if (result.Succeeded || result.Status == ModeStatus.Cancelled) State = PanelState.Idle;
        else Fail(mode, result);
        ModeApplied?.Invoke(mode, result);
    }

    public Task RetryAsync() => _lastModeId is { } id ? ApplyModeAsync(id) : Task.CompletedTask;

    public void DismissError()
    {
        _missing = [];
        ErrorTitle = ErrorMessage = null;
        State = PanelState.Idle;
    }

    public async Task ToggleDisplayAsync(string id)
    {
        if (IsBusy || Displays.FirstOrDefault(d => d.Id == id) is not { CanToggle: true } item) return;
        await Guard("Não foi possível alterar a tela",
            () => Task.Run(() => { if (item.IsOn) displays.Deactivate(id); else displays.Activate(id); }));
    }

    public async Task SetOutputAsync(string id)
    {
        if (IsBusy || Outputs.FirstOrDefault(o => o.Id == id) is not { IsCurrent: false }) return;
        await Guard("Não foi possível trocar a saída de áudio", () => Task.Run(() => audio.SetDefault(id)));
    }

    private async Task Guard(string errorTitle, Func<Task> action)
    {
        try { await action(); }
        catch (Exception e) when (e is InvalidOperationException or DisplayNotFoundException
                                      or AudioDeviceNotFoundException or Win32Exception or COMException)
        {
            await RefreshAsync();
            ErrorTitle = errorTitle;
            ErrorMessage = e.Message;
            State = PanelState.Error;
            return;
        }
        await RefreshAsync();
    }

    private void Fail(Mode mode, ModeResult result)
    {
        switch (result.Reason)
        {
            case ModeReason.DisplayNotFound:
                _missing = mode.Displays.Where(r => r.Action == DisplayAction.On
                    && !_displays.Any(d => d.Id == r.DisplayId || d.Name == r.DisplayName)).ToList();
                var names = _missing.Count > 0 ? string.Join(", ", _missing.Select(r => r.DisplayName)) : "Tela";
                ErrorTitle = $"{names} não detectada";
                ErrorMessage = "Confira se a TV está ligada e se o cabo HDMI está firme na placa de vídeo. Nada foi alterado.";
                break;
            case ModeReason.AudioDeviceNotAppeared:
                ErrorTitle = $"A saída de áudio {mode.Audio.DeviceName ?? mode.Audio.DeviceId} não apareceu";
                ErrorMessage = "A tela continua ligada. Tente de novo em instantes.";
                break;
            default:
                ErrorTitle = "Não foi possível aplicar o modo";
                ErrorMessage = result.Message;
                break;
        }
        State = PanelState.Error;
    }

    private void Rebuild()
    {
        var waiting = State == PanelState.WaitingAudio;
        var pendingDisplayIds = waiting && _modes.FirstOrDefault(m => m.Id == _pendingModeId) is { } pm
            ? pm.Displays.Where(r => r.Action == DisplayAction.On).Select(r => r.DisplayId).ToHashSet()
            : [];

        Replace(Modes, _modes.Select(m => new ModeCard(
            m.Id, m.Name, Describe(m), m.Id == _modeState.ActiveModeId && !IsBusy, m.Id == _pendingModeId)));

        var tvIds = _modes.SelectMany(m => m.Displays).Where(r => r.Action != DisplayAction.Keep).Select(r => r.DisplayId).ToHashSet();
        var rows = _displays.Select(d => new DisplayItem(
            d.Id, d.Name,
            !d.IsActive ? "Desativada" : pendingDisplayIds.Contains(d.Id) ? "Ativa · aguardando áudio" : "Ativa",
            d.IsActive, d.IsPrimary, CanToggle: !d.IsPrimary && !IsBusy, Icon: tvIds.Contains(d.Id) ? "tv" : "monitor")).ToList();
        rows.AddRange(_missing.Select(r => new DisplayItem(r.DisplayId, r.DisplayName, "Não detectada", false, false, false, true, "tv")));
        Replace(Displays, rows);

        Replace(Outputs, _outputs.Select(o => new AudioItem(
            o.Id, o.Name, o.IsDefault ? "Saída atual" : o.IsDefaultCommunications ? "Em uso nas chamadas" : "", o.IsDefault, IconFor(o.Name))));
    }

    private static string IconFor(string name)
    {
        var n = name.ToLowerInvariant();
        if (n.Contains("tv") || n.Contains("hdmi")) return "tv";
        if (n.Contains("fone") || n.Contains("headphone") || n.Contains("headset") || n.Contains("kraken")) return "headphones";
        return "speaker";
    }

    private static string Describe(Mode m)
    {
        var on = m.Displays.Where(r => r.Action == DisplayAction.On).Select(r => r.DisplayName).ToList();
        return on.Count > 0 ? "Telas + " + string.Join(", ", on) : "Só as telas do PC";
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var i in items) target.Add(i);
    }

    /// <summary>Entrega o passo na hora, na thread de quem chamou (a de interface no app).</summary>
    private sealed class SyncProgress(Action<ModeStep> onStep) : IProgress<ModeStep>
    {
        public void Report(ModeStep value) => onStep(value);
    }
}
