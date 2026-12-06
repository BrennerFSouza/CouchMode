using ScreenSound.Core.Audio;
using ScreenSound.Core.Displays;
using ScreenSound.Core.Modes;

namespace ScreenSound.Core.Tests;

/// <summary>
/// O Windows nomeia a saída da TV "Panasonic-TV (NVIDIA High Definition Audio)", enquanto a tela se chama
/// "Panasonic-TV": um modo criado só com o nome da tela precisa achar a saída pelo começo do nome.
/// </summary>
public class ModeServiceDeviceNamePrefixTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ss-tests-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private static AudioDeviceInfo A(string id, string name, AudioDeviceState st = AudioDeviceState.Active, bool def = false)
        => new(id, name, st, def, false, false);

    private static Mode TvByName(string name) => new("tv", "Modo TV", [], null,
        new AudioTarget(AudioTargetKind.Device, null, name));

    private (ModeService, FakeAudioApi) Make(params AudioDeviceInfo[] devices)
    {
        var aud = new FakeAudioApi(devices);
        var svc = new ModeService(new DisplayService(new FakeDisplayApi(new DisplayInfo("main", "main", true, true, false))),
            new AudioService(aud), new ModeStateStore(Path.Combine(_dir, "state.json")), new FakeDelay(),
            new ModeOptions(WaitTimeout: TimeSpan.FromSeconds(1), WaitInterval: TimeSpan.FromSeconds(1)));
        return (svc, aud);
    }

    [Fact]
    public async Task Device_name_matches_the_start_of_a_longer_output_name()
    {
        var (svc, aud) = Make(A("razer", "Razer", def: true), A("tv", "Panasonic-TV (NVIDIA High Definition Audio)"));

        var r = await svc.ApplyAsync(TvByName("Panasonic-TV"));

        Assert.Equal(ModeStatus.Applied, r.Status);
        Assert.Contains("Media:tv", aud.Calls);
    }

    [Fact]
    public async Task Ambiguous_prefix_does_not_pick_any_output()
    {
        var (svc, aud) = Make(A("razer", "Razer", def: true),
            A("tv1", "Panasonic-TV (NVIDIA High Definition Audio)"), A("tv2", "Panasonic-TV (Outro driver)"));

        var r = await svc.ApplyAsync(TvByName("Panasonic-TV"));

        Assert.Equal(ModeStatus.WaitingTimedOut, r.Status);
        Assert.Empty(aud.Calls);
    }
}
