using CouchMode.Core.Modes;

namespace CouchMode.Core.Tests;

public class ModeOptionsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cm-opt-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void Old_config_without_new_options_gets_their_defaults()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, """{ "Modes": [], "Options": { "ChangeCommunications": true } }""");

        var options = new ModeSettingsStore(path).Load().Options;

        Assert.True(options.ChangeCommunications);
        Assert.True(options.Notify);
        Assert.False(options.ShowHiddenDevices);
    }

    [Fact]
    public void New_options_roundtrip()
    {
        var store = new ModeSettingsStore(Path.Combine(_dir, "config.json"));
        store.Save(new ModeSettings([], new ModeOptions(ShowHiddenDevices: true, Notify: false)));

        var options = store.Load().Options;

        Assert.False(options.Notify);
        Assert.True(options.ShowHiddenDevices);
    }
}
