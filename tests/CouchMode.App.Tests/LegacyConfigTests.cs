using CouchMode.App.Services;
using Xunit;

namespace CouchMode.App.Tests;

public sealed class LegacyConfigTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("couchmode-legacy-").FullName;
    private string Old => Path.Combine(_root, "ScreenSound");
    private string New => Path.Combine(_root, "CouchMode");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static void Put(string dir, string file, string text)
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, file), text);
    }

    [Fact]
    public void Copies_config_and_state_and_keeps_the_old_folder()
    {
        Put(Old, "config.json", "config antiga");
        Put(Old, "state.json", "estado antigo");

        LegacyConfig.Migrate(Old, New);

        Assert.Equal("config antiga", File.ReadAllText(Path.Combine(New, "config.json")));
        Assert.Equal("estado antigo", File.ReadAllText(Path.Combine(New, "state.json")));
        Assert.True(File.Exists(Path.Combine(Old, "config.json")));
    }

    [Fact]
    public void Does_not_touch_an_existing_new_folder()
    {
        Put(Old, "config.json", "antiga");
        Put(Old, "state.json", "antigo");
        Put(New, "config.json", "atual");

        LegacyConfig.Migrate(Old, New);

        Assert.Equal("atual", File.ReadAllText(Path.Combine(New, "config.json")));
        Assert.False(File.Exists(Path.Combine(New, "state.json")));
    }

    [Fact]
    public void Does_nothing_without_an_old_folder()
    {
        LegacyConfig.Migrate(Old, New);

        Assert.False(Directory.Exists(New));
    }
}
