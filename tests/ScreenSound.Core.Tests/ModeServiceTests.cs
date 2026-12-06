using ScreenSound.Core.Audio;
using ScreenSound.Core.Displays;
using ScreenSound.Core.Modes;

namespace ScreenSound.Core.Tests;

public class FakeDelay : IDelay
{
    public int Count { get; private set; }
    public Action<int>? OnDelay { get; set; }
    public Task Delay(TimeSpan time, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Count++;
        OnDelay?.Invoke(Count);
        return Task.CompletedTask;
    }
}

public class ModeServiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ss-tests-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private static DisplayInfo D(string id, bool active, bool primary = false) => new(id, id, active, primary, false);
    private static AudioDeviceInfo A(string id, AudioDeviceState st = AudioDeviceState.Active, bool def = false, bool comm = false)
        => new(id, id, st, def, comm, false);

    private readonly FakeDisplayApi _disp = new(D("main", true, true), D("side", true), D("tv", false));
    private readonly FakeAudioApi _aud = new(A("razer", def: true), A("chat", comm: true), A("tvAudio", AudioDeviceState.NotPresent));
    private readonly FakeDelay _delay = new();

    private ModeStateStore Store => new(Path.Combine(_dir, "state.json"));

    private ModeService Svc(ModeOptions? o = null) =>
        new(new DisplayService(_disp), new AudioService(_aud), Store, _delay,
            o ?? new ModeOptions(WaitTimeout: TimeSpan.FromSeconds(3), WaitInterval: TimeSpan.FromSeconds(1)));

    private static Mode Tv(string tvDisplay = "tv", string tvAudio = "tvAudio") => new("tv", "Modo TV",
        [new DisplayRule(tvDisplay, "tv", DisplayAction.On)], null,
        new AudioTarget(AudioTargetKind.Device, tvAudio, "tvAudio"));

    private static Mode Normal(string? fallback = null) => new("normal", "Modo normal",
        [new DisplayRule("tv", "tv", DisplayAction.Off)], null,
        new AudioTarget(AudioTargetKind.Previous, FallbackDeviceId: fallback));

    // faz a saída da TV aparecer depois de n esperas
    private void TvAudioAppearsAfter(int n) => _delay.OnDelay = c =>
    {
        if (c == n) _aud.Devices[_aud.Devices.FindIndex(d => d.Id == "tvAudio")] = A("tvAudio");
    };

    [Fact]
    public async Task Tv_activates_screen_waits_for_audio_then_switches_media_only()
    {
        TvAudioAppearsAfter(2);

        var r = await Svc().ApplyAsync(Tv());

        Assert.Equal(ModeStatus.Applied, r.Status);
        Assert.Equal(new[] { "activate:tv" }, _disp.Calls);
        Assert.Equal(2, _delay.Count);
        Assert.Equal(new[] { "Media:tvAudio" }, _aud.Calls);   // comunicação intocada
        Assert.Equal("chat", new AudioService(_aud).GetDefaults().CommunicationsId);
        Assert.Contains(r.Steps, s => s.Kind == ModeStepKind.WaitingForAudio);
    }

    [Fact]
    public async Task Tv_remembers_previous_audio_in_state()
    {
        TvAudioAppearsAfter(1);
        await Svc().ApplyAsync(Tv());

        var s = Store.Load();
        Assert.Equal("tv", s.ActiveModeId);
        Assert.Equal(new AudioDefaults("razer", "chat"), s.RememberedAudio);
    }

    [Fact]
    public async Task Tv_switches_communications_only_when_option_is_on()
    {
        TvAudioAppearsAfter(1);
        await Svc(new ModeOptions(ChangeCommunications: true, WaitTimeout: TimeSpan.FromSeconds(3), WaitInterval: TimeSpan.FromSeconds(1)))
            .ApplyAsync(Tv());

        Assert.Equal(new[] { "Media:tvAudio", "Communications:tvAudio" }, _aud.Calls);
    }

    [Fact]
    public async Task Tv_audio_never_appears_keeps_screen_and_state_and_reports_waiting()
    {
        var r = await Svc().ApplyAsync(Tv());

        Assert.Equal(ModeStatus.WaitingTimedOut, r.Status);
        Assert.Equal(ModeReason.AudioDeviceNotAppeared, r.Reason);
        Assert.Equal(new[] { "activate:tv" }, _disp.Calls);     // não desfez
        Assert.Empty(_aud.Calls);
        Assert.Equal(3, _delay.Count);                          // timeout 3s / intervalo 1s
        Assert.Equal(new AudioDefaults("razer", "chat"), Store.Load().RememberedAudio);
    }

    [Fact]
    public async Task Tv_applied_twice_does_not_overwrite_remembered_audio()
    {
        TvAudioAppearsAfter(1);
        await Svc().ApplyAsync(Tv());
        var again = await Svc().ApplyAsync(Tv());

        Assert.Equal(ModeStatus.AlreadyApplied, again.Status);
        Assert.Equal(new AudioDefaults("razer", "chat"), Store.Load().RememberedAudio);
        Assert.Equal(new[] { "activate:tv" }, _disp.Calls);
        Assert.Equal(new[] { "Media:tvAudio" }, _aud.Calls);
    }

    [Fact]
    public async Task Tv_display_missing_is_error_before_any_change()
    {
        var r = await Svc().ApplyAsync(Tv() with { Displays = [new DisplayRule("ghost", "ghost", DisplayAction.On)] });

        Assert.Equal(ModeStatus.Error, r.Status);
        Assert.Equal(ModeReason.DisplayNotFound, r.Reason);
        Assert.Empty(_disp.Calls);
        Assert.Empty(_aud.Calls);
    }

    [Fact]
    public async Task Display_resolved_by_name_when_id_changed()
    {
        TvAudioAppearsAfter(1);
        var mode = Tv() with { Displays = [new DisplayRule("old-path", "tv", DisplayAction.On)] };

        var r = await Svc().ApplyAsync(mode);

        Assert.Equal(ModeStatus.Applied, r.Status);
        Assert.Equal(new[] { "activate:tv" }, _disp.Calls);
    }

    [Fact]
    public async Task Audio_resolved_by_name_when_id_changed()
    {
        TvAudioAppearsAfter(1);
        var mode = Tv() with { Audio = new AudioTarget(AudioTargetKind.Device, "old-endpoint", "tvAudio") };

        var r = await Svc().ApplyAsync(mode);

        Assert.Equal(ModeStatus.Applied, r.Status);
        Assert.Equal(new[] { "Media:tvAudio" }, _aud.Calls);
    }

    [Fact]
    public async Task Normal_deactivates_tv_and_restores_previous_audio()
    {
        TvAudioAppearsAfter(1);
        await Svc().ApplyAsync(Tv());
        _aud.Calls.Clear(); _disp.Calls.Clear();

        var r = await Svc().ApplyAsync(Normal());

        Assert.Equal(ModeStatus.Applied, r.Status);
        Assert.Equal(new[] { "deactivate:tv" }, _disp.Calls);
        Assert.Equal(new[] { "Media:razer" }, _aud.Calls);
        var s = Store.Load();
        Assert.Equal("normal", s.ActiveModeId);
        Assert.Null(s.RememberedAudio);
    }

    [Fact]
    public async Task Normal_uses_fallback_when_previous_device_vanished()
    {
        TvAudioAppearsAfter(1);
        await Svc().ApplyAsync(Tv());
        _aud.Devices.RemoveAll(d => d.Id == "razer");
        _aud.Devices.Add(A("speakers"));
        _aud.Calls.Clear();

        var r = await Svc().ApplyAsync(Normal(fallback: "speakers"));

        Assert.Equal(ModeStatus.Applied, r.Status);
        Assert.Equal(new[] { "Media:speakers" }, _aud.Calls);
    }

    [Fact]
    public async Task Normal_without_state_and_without_fallback_changes_screens_only_with_warning()
    {
        var r = await Svc().ApplyAsync(Normal());   // tv já está desativada → nada muda de tela

        Assert.Equal(ModeStatus.AlreadyApplied, r.Status);
        Assert.Equal(ModeReason.NoAudioToRestore, r.Reason);
        Assert.Empty(_aud.Calls);
    }

    [Fact]
    public async Task Normal_without_state_uses_fallback_device()
    {
        _aud.Devices.Add(A("speakers"));
        var r = await Svc().ApplyAsync(Normal(fallback: "speakers"));

        Assert.True(r.Succeeded);
        Assert.Equal(new[] { "Media:speakers" }, _aud.Calls);
    }

    [Fact]
    public async Task Keep_audio_does_not_touch_audio_or_state_memory()
    {
        var mode = Tv() with { Audio = new AudioTarget(AudioTargetKind.Keep) };
        var r = await Svc().ApplyAsync(mode);

        Assert.Equal(ModeStatus.Applied, r.Status);
        Assert.Empty(_aud.Calls);
        Assert.Null(Store.Load().RememberedAudio);
    }

    [Fact]
    public async Task Primary_is_set_after_activation_and_off_runs_last()
    {
        var mode = new Mode("m", "m",
            [new DisplayRule("side", "side", DisplayAction.Off), new DisplayRule("tv", "tv", DisplayAction.On)],
            "tv", new AudioTarget(AudioTargetKind.Keep));

        await Svc().ApplyAsync(mode);

        Assert.Equal(new[] { "activate:tv", "primary:tv", "deactivate:side" }, _disp.Calls);
    }

    [Fact]
    public async Task Display_failure_is_reported_as_error_with_message()
    {
        // desativar a única tela ativa lança InvalidOperationException no núcleo
        var only = new FakeDisplayApi(D("main", true, true), D("tv", false));
        var svc = new ModeService(new DisplayService(only), new AudioService(_aud), Store, _delay, new ModeOptions());
        var mode = new Mode("m", "m", [new DisplayRule("main", "main", DisplayAction.Off)], null, new AudioTarget(AudioTargetKind.Keep));

        var r = await svc.ApplyAsync(mode);

        Assert.Equal(ModeStatus.Error, r.Status);
        Assert.Equal(ModeReason.DisplayFailed, r.Reason);
        Assert.Contains("última tela", r.Message);
    }

    [Fact]
    public async Task Cancellation_while_waiting_keeps_state()
    {
        using var cts = new CancellationTokenSource();
        _delay.OnDelay = _ => cts.Cancel();
        var r = await Svc().ApplyAsync(Tv(), cts.Token);
        // FakeDelay lança no próximo Delay
        Assert.Equal(ModeStatus.Cancelled, r.Status);
        Assert.Equal(new AudioDefaults("razer", "chat"), Store.Load().RememberedAudio);
    }

    [Fact]
    public async Task Progress_reports_steps()
    {
        TvAudioAppearsAfter(1);
        var steps = new List<ModeStep>();
        await Svc().ApplyAsync(Tv(), progress: new SyncProgress(steps.Add));

        Assert.Contains(steps, s => s.Kind == ModeStepKind.ApplyingDisplays);
        Assert.Contains(steps, s => s.Kind == ModeStepKind.SwitchingAudio);
    }

    private sealed class SyncProgress(Action<ModeStep> a) : IProgress<ModeStep>
    {
        public void Report(ModeStep value) => a(value);
    }
}
