using ScreenSound.App.ViewModels;
using ScreenSound.Core.Audio;
using ScreenSound.Core.Displays;
using ScreenSound.Core.Modes;

namespace ScreenSound.App.Tests;

public class PanelViewModelTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ss-app-tests-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private static DisplayInfo D(string id, bool active, bool primary = false, bool virt = false) =>
        new(id, "Nome-" + id, active, primary, virt);
    private static AudioDeviceInfo A(string id, AudioDeviceState st = AudioDeviceState.Active, bool def = false,
        bool comm = false, bool virt = false) => new(id, "Nome-" + id, st, def, comm, virt);

    private readonly FakeDisplayApi _disp = new(D("main", true, true), D("side", true), D("tv", false));
    private readonly FakeAudioApi _aud = new(A("razer", def: true), A("chat", comm: true),
        A("tvAudio", AudioDeviceState.NotPresent), A("parsec", virt: true));
    private readonly FakeDelay _delay = new();

    private ModeStateStore Store => new(Path.Combine(_dir, "state.json"));

    private static readonly Mode Tv = new("tv", "Modo TV", [new DisplayRule("tv", "Nome-tv", DisplayAction.On)], null,
        new AudioTarget(AudioTargetKind.Device, "tvAudio", "Nome-tvAudio"));
    private static readonly Mode Normal = new("normal", "Modo normal", [new DisplayRule("tv", "Nome-tv", DisplayAction.Off)], null,
        new AudioTarget(AudioTargetKind.Previous));

    private PanelViewModel Vm(params Mode[] modes)
    {
        var displays = new DisplayService(_disp);
        var audio = new AudioService(_aud);
        var options = new ModeOptions(WaitTimeout: TimeSpan.FromSeconds(3), WaitInterval: TimeSpan.FromSeconds(1));
        var service = new ModeService(displays, audio, Store, _delay, options);
        return new PanelViewModel(displays, audio, service, Store, modes.Length == 0 ? [Tv, Normal] : modes);
    }

    [Fact]
    public async Task Refresh_lists_displays_with_status_and_primary_and_hides_virtual_outputs()
    {
        var vm = Vm();
        await vm.RefreshAsync();

        Assert.Equal(["Nome-main", "Nome-side", "Nome-tv"], vm.Displays.Select(d => d.Name));
        var main = vm.Displays[0];
        Assert.True(main.IsOn); Assert.True(main.IsPrimary); Assert.False(main.CanToggle);
        Assert.Equal("Ativa", main.Status);
        var tv = vm.Displays[2];
        Assert.False(tv.IsOn); Assert.True(tv.CanToggle); Assert.Equal("Desativada", tv.Status);

        // só saídas ativas e não virtuais; a atual vem marcada
        Assert.Equal(["Nome-razer", "Nome-chat"], vm.Outputs.Select(o => o.Name));
        Assert.True(vm.Outputs[0].IsCurrent);
        Assert.False(vm.Outputs[1].IsCurrent);
    }

    [Fact]
    public async Task Refresh_marks_the_active_mode_from_the_saved_state_and_describes_each_mode()
    {
        Store.Save(new ModeState("tv"));
        var vm = Vm();
        await vm.RefreshAsync();

        Assert.Equal(["Modo TV", "Modo normal"], vm.Modes.Select(m => m.Name));
        Assert.True(vm.Modes[0].IsActive);
        Assert.False(vm.Modes[1].IsActive);
        Assert.Equal("Telas + Nome-tv", vm.Modes[0].Subtitle);
        Assert.Equal("Só as telas do PC", vm.Modes[1].Subtitle);
    }

    [Fact]
    public async Task Without_modes_the_panel_says_nothing_is_configured()
    {
        var vm = new PanelViewModel(new DisplayService(_disp), new AudioService(_aud),
            new ModeService(new DisplayService(_disp), new AudioService(_aud), Store, _delay, new ModeOptions()), Store, []);
        await vm.RefreshAsync();
        Assert.True(vm.HasNoModes);
    }

    private void TvAudioAppearsAfter(int n) => _delay.OnDelay = c =>
    {
        if (c == n) _aud.Devices[_aud.Devices.FindIndex(d => d.Id == "tvAudio")] = A("tvAudio");
    };

    [Fact]
    public async Task Applying_a_mode_goes_through_waiting_for_audio_then_back_to_idle_with_the_mode_active()
    {
        var seen = new List<(PanelState State, string? Waiting, bool Pending, bool CanToggle)>();
        var vm = Vm();
        await vm.RefreshAsync();
        _delay.OnDelay = c =>
        {
            seen.Add((vm.State, vm.WaitingAudioName, vm.Modes[0].IsPending, vm.Displays.All(d => !d.CanToggle)));
            if (c == 2) _aud.Devices[_aud.Devices.FindIndex(d => d.Id == "tvAudio")] = A("tvAudio");
        };
        (Mode, ModeResult)? raised = null;
        vm.ModeApplied += (m, r) => raised = (m, r);

        await vm.ApplyModeAsync("tv");

        Assert.All(seen, s => Assert.Equal((PanelState.WaitingAudio, "Nome-tvAudio", true, true), s));
        Assert.Equal(PanelState.Idle, vm.State);
        Assert.Equal(ModeStatus.Applied, raised!.Value.Item2.Status);
        Assert.Equal("tv", raised.Value.Item1.Id);
        Assert.True(vm.Modes[0].IsActive);
        Assert.False(vm.Modes[0].IsPending);
        Assert.True(vm.Displays.Single(d => d.Id == "tv").IsOn);
        Assert.True(vm.Outputs.Single(o => o.Id == "tvAudio").IsCurrent);
    }

    [Fact]
    public async Task Display_not_found_is_an_error_naming_the_tv_and_retry_applies_the_same_mode_again()
    {
        _disp.Displays.RemoveAll(d => d.Id == "tv");
        var vm = Vm();
        await vm.RefreshAsync();

        await vm.ApplyModeAsync("tv");

        Assert.Equal(PanelState.Error, vm.State);
        Assert.Equal("Nome-tv não detectada", vm.ErrorTitle);
        Assert.Contains("cabo HDMI", vm.ErrorMessage);
        var row = vm.Displays.Single(d => d.Id == "tv");
        Assert.True(row.IsUnavailable); Assert.False(row.CanToggle); Assert.Equal("Não detectada", row.Status);

        _disp.Displays.Add(D("tv", false));
        TvAudioAppearsAfter(1);
        await vm.RetryAsync();

        Assert.Equal(PanelState.Idle, vm.State);
        Assert.True(vm.Modes[0].IsActive);
    }

    [Fact]
    public async Task Audio_that_never_appears_is_an_error_and_dismiss_goes_back_to_idle()
    {
        var vm = Vm();
        await vm.RefreshAsync();

        await vm.ApplyModeAsync("tv");

        Assert.Equal(PanelState.Error, vm.State);
        Assert.Contains("Nome-tvAudio", vm.ErrorTitle);
        Assert.True(vm.Displays.Single(d => d.Id == "tv").IsOn); // a tela continua ligada

        vm.DismissError();
        Assert.Equal(PanelState.Idle, vm.State);
        Assert.Null(vm.ErrorTitle);
    }

    [Fact]
    public async Task Toggling_a_display_and_choosing_an_output_call_the_services()
    {
        var vm = Vm();
        await vm.RefreshAsync();

        await vm.ToggleDisplayAsync("tv");
        Assert.True(vm.Displays.Single(d => d.Id == "tv").IsOn);
        await vm.ToggleDisplayAsync("tv");
        Assert.False(vm.Displays.Single(d => d.Id == "tv").IsOn);

        await vm.SetOutputAsync("chat");
        Assert.True(vm.Outputs.Single(o => o.Id == "chat").IsCurrent);
        Assert.False(vm.Outputs.Single(o => o.Id == "razer").IsCurrent);
    }

    [Fact]
    public async Task Toggling_the_primary_display_is_ignored()
    {
        var vm = Vm();
        await vm.RefreshAsync();
        await vm.ToggleDisplayAsync("main");
        Assert.DoesNotContain(_disp.Calls, c => c.EndsWith(":main"));
    }
}
