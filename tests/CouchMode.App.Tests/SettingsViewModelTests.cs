using CouchMode.App.ViewModels;
using CouchMode.Core.Modes;

namespace CouchMode.App.Tests;

public class SettingsViewModelTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cm-set-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private ModeSettingsStore Store => new(Path.Combine(_dir, "config.json"));
    private static readonly Mode Tv = new("tv", "Modo TV", [], null, new AudioTarget(AudioTargetKind.Keep));

    [Fact]
    public void Shows_factory_defaults()
    {
        var vm = new SettingsViewModel(Store);

        Assert.True(vm.Notify);
        Assert.False(vm.ChangeCommunications);
        Assert.False(vm.ShowHiddenDevices);
    }

    [Fact]
    public void Each_switch_is_saved_at_once_keeping_modes_and_other_options()
    {
        Store.Save(new ModeSettings([Tv], new ModeOptions(WaitTimeout: TimeSpan.FromSeconds(9))));
        var vm = new SettingsViewModel(Store);
        ModeSettings? published = null;
        vm.Changed += s => published = s;

        vm.ChangeCommunications = true;
        vm.Notify = false;
        vm.ShowHiddenDevices = true;

        var saved = Store.Load();
        Assert.True(saved.Options.ChangeCommunications);
        Assert.False(saved.Options.Notify);
        Assert.True(saved.Options.ShowHiddenDevices);
        Assert.Equal(TimeSpan.FromSeconds(9), saved.Options.Timeout);
        Assert.Equal("tv", Assert.Single(saved.Modes).Id);
        Assert.True(published!.Options.ShowHiddenDevices);
    }
}
