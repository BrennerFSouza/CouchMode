using ScreenSound.App.Services;
using ScreenSound.Core.Audio;
using ScreenSound.Core.Displays;
using ScreenSound.Core.Modes;

namespace ScreenSound.App.Tests;

public class FirstRunModesTests
{
    private static DisplayInfo D(string id, bool active, bool primary = false, bool virt = false) =>
        new(id, "Nome-" + id, active, primary, virt);

    [Fact]
    public void Single_inactive_real_display_becomes_the_tv_in_both_modes()
    {
        var modes = FirstRunModes.TryCreate([D("main", true, true), D("tv", false)]);

        Assert.NotNull(modes);
        var tv = Assert.Single(modes, m => m.Id == "tv");
        Assert.Equal("Modo TV", tv.Name);
        Assert.Equal([new DisplayRule("tv", "Nome-tv", DisplayAction.On)], tv.Displays);
        Assert.Equal(new AudioTarget(AudioTargetKind.Device, null, "Nome-tv"), tv.Audio);

        var normal = Assert.Single(modes, m => m.Id == "normal");
        Assert.Equal("Modo normal", normal.Name);
        Assert.Equal([new DisplayRule("tv", "Nome-tv", DisplayAction.Off)], normal.Displays);
        Assert.Equal(AudioTargetKind.Previous, normal.Audio.Kind);
    }

    [Fact]
    public void Ignores_virtual_displays_when_looking_for_the_tv()
    {
        var modes = FirstRunModes.TryCreate([D("main", true, true), D("tv", false), D("parsec", false, virt: true)]);
        Assert.NotNull(modes);
    }

    [Fact]
    public void No_candidate_or_several_candidates_means_not_configured()
    {
        Assert.Null(FirstRunModes.TryCreate([D("main", true, true), D("side", true)]));
        Assert.Null(FirstRunModes.TryCreate([D("main", true, true), D("a", false), D("b", false)]));
    }
}
