using CouchMode.App.Services;
using CouchMode.App.ViewModels;
using CouchMode.Core.Audio;
using CouchMode.Core.Displays;
using CouchMode.Core.Modes;

namespace CouchMode.App.Tests;

public class SettingsApplyTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cm-apply-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private readonly FakeDisplayApi _disp = new(
        new DisplayInfo("main", "Principal", true, true, false),
        new DisplayInfo("virt", "Parsec", true, false, true));
    private readonly FakeAudioApi _aud = new(
        new AudioDeviceInfo("razer", "Razer", AudioDeviceState.Active, true, false, false),
        new AudioDeviceInfo("steam", "Steam Streaming", AudioDeviceState.Active, false, false, true),
        new AudioDeviceInfo("fone", "Fone", AudioDeviceState.Active, false, false, false));

    private static readonly Mode Fone = new("tv", "Modo TV", [], null,
        new AudioTarget(AudioTargetKind.Device, "fone", "Fone"));

    private PanelViewModel Vm()
    {
        var displays = new DisplayService(_disp);
        var audio = new AudioService(_aud);
        var store = new ModeStateStore(Path.Combine(_dir, "state.json"));
        var service = new ModeService(displays, audio, store, new FakeDelay(), new ModeOptions());
        return new PanelViewModel(displays, audio, service, store, []);
    }

    [Fact]
    public async Task New_modes_appear_without_restarting()
    {
        var vm = Vm();
        await vm.RefreshAsync();

        await vm.ApplySettingsAsync(new ModeSettings([Fone], new ModeOptions()));

        Assert.False(vm.HasNoModes);
        Assert.Equal(["Modo TV"], vm.Modes.Select(m => m.Name));
    }

    [Fact]
    public async Task Showing_hidden_devices_lists_virtual_displays_and_outputs()
    {
        var vm = Vm();
        await vm.RefreshAsync();
        Assert.DoesNotContain(vm.Displays, d => d.Name == "Parsec");

        await vm.ApplySettingsAsync(new ModeSettings([], new ModeOptions(ShowHiddenDevices: true)));

        Assert.Contains(vm.Displays, d => d.Name == "Parsec");
        Assert.Contains(vm.Outputs, o => o.Name == "Steam Streaming");
    }

    [Fact]
    public async Task Turning_on_communications_applies_to_the_next_mode()
    {
        var vm = Vm();
        await vm.ApplySettingsAsync(new ModeSettings([Fone], new ModeOptions(ChangeCommunications: true)));

        await vm.ApplyModeAsync("tv");

        Assert.Contains("Communications:fone", _aud.Calls);
    }

    [Theory]
    [InlineData(ModeStatus.Applied, false)]
    [InlineData(ModeStatus.AlreadyApplied, false)]
    [InlineData(ModeStatus.Error, true)]
    [InlineData(ModeStatus.WaitingTimedOut, true)]
    public void With_notifications_off_only_failures_are_shown(ModeStatus status, bool shown)
    {
        var result = new ModeResult(status, ModeReason.None, "x", []);

        var notice = NotificationMessages.For(Fone, result, "Fone", notifySuccess: false);

        Assert.Equal(shown, notice is not null);
    }
}
