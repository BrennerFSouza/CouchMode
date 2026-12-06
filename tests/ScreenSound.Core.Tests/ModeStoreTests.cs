using ScreenSound.Core.Audio;
using ScreenSound.Core.Modes;

namespace ScreenSound.Core.Tests;

public class ModeStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ss-tests-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void State_roundtrips_and_creates_folder()
    {
        var store = new ModeStateStore(Path.Combine(_dir, "sub", "state.json"));
        store.Save(new ModeState("tv", new AudioDefaults("razer", "chat")));

        var s = store.Load();
        Assert.Equal("tv", s.ActiveModeId);
        Assert.Equal(new AudioDefaults("razer", "chat"), s.RememberedAudio);
    }

    [Fact]
    public void State_missing_or_corrupt_gives_empty_state()
    {
        var path = Path.Combine(_dir, "state.json");
        Assert.Equal(new ModeState(), new ModeStateStore(path).Load());

        Directory.CreateDirectory(_dir);
        File.WriteAllText(path, "{ não é json");
        Assert.Equal(new ModeState(), new ModeStateStore(path).Load());
    }

    [Fact]
    public void Settings_roundtrip()
    {
        var store = new ModeSettingsStore(Path.Combine(_dir, "config.json"));
        var settings = new ModeSettings(
            [new Mode("tv", "Modo TV",
                [new DisplayRule("p1", "Panasonic-TV", DisplayAction.On), new DisplayRule("p2", "KG241Q S", DisplayAction.Keep)],
                null, new AudioTarget(AudioTargetKind.Device, "tvAudio", "Panasonic-TV"))],
            new ModeOptions(ChangeCommunications: true, WaitTimeout: TimeSpan.FromSeconds(12)));
        store.Save(settings);

        var loaded = store.Load();
        Assert.Equal(settings.Modes[0].Displays, loaded.Modes[0].Displays);
        Assert.Equal(settings.Modes[0].Audio, loaded.Modes[0].Audio);
        Assert.True(loaded.Options.ChangeCommunications);
        Assert.Equal(TimeSpan.FromSeconds(12), loaded.Options.Timeout);
    }

    [Fact]
    public void Settings_missing_or_corrupt_gives_defaults_without_comm()
    {
        var path = Path.Combine(_dir, "config.json");
        var d = new ModeSettingsStore(path).Load();
        Assert.Empty(d.Modes);
        Assert.False(d.Options.ChangeCommunications);

        Directory.CreateDirectory(_dir);
        File.WriteAllText(path, "lixo");
        Assert.Empty(new ModeSettingsStore(path).Load().Modes);
    }
}
