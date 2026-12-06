using ScreenSound.Core.Audio;

namespace ScreenSound.Core.Tests;

public class FakeAudioApi : IAudioApi
{
    public List<AudioDeviceInfo> Devices { get; }
    public List<string> Calls { get; } = new();

    public FakeAudioApi(params AudioDeviceInfo[] devices) => Devices = devices.ToList();

    public IReadOnlyList<AudioDeviceInfo> QueryRenderDevices() => Devices.ToList();

    public void SetDefault(string id, AudioRole role)
    {
        Calls.Add($"{role}:{id}");
        for (var i = 0; i < Devices.Count; i++)
            Devices[i] = role == AudioRole.Media
                ? Devices[i] with { IsDefault = Devices[i].Id == id }
                : Devices[i] with { IsDefaultCommunications = Devices[i].Id == id };
    }
}

public class AudioServiceTests
{
    private static AudioDeviceInfo A(string id, AudioDeviceState st = AudioDeviceState.Active,
        bool def = false, bool comm = false, bool virt = false) => new(id, id, st, def, comm, virt);

    private static (AudioService, FakeAudioApi) Make(params AudioDeviceInfo[] ds)
    {
        var api = new FakeAudioApi(ds);
        return (new AudioService(api), api);
    }

    [Fact]
    public void List_hides_virtual_and_inactive_by_default()
    {
        var (s, _) = Make(A("razer", def: true), A("tv", AudioDeviceState.NotPresent),
            A("steam", virt: true), A("off", AudioDeviceState.Disabled));

        Assert.Equal(new[] { "razer" }, s.List().Select(d => d.Id));
        Assert.Equal(new[] { "razer", "steam" }, s.List(includeVirtual: true).Select(d => d.Id));
        Assert.Equal(new[] { "razer", "tv", "off" }, s.List(includeInactive: true).Select(d => d.Id));
        Assert.Equal(4, s.List(true, true).Count);
    }

    [Fact]
    public void Find_returns_device_in_any_state_or_null()
    {
        var (s, _) = Make(A("tv", AudioDeviceState.NotPresent));

        Assert.Equal(AudioDeviceState.NotPresent, s.Find("tv")!.State);
        Assert.Null(s.Find("x"));
    }

    [Fact]
    public void GetDefaults_reports_media_and_communications()
    {
        var (s, _) = Make(A("a", def: true), A("b", comm: true));

        Assert.Equal(new AudioDefaults("a", "b"), s.GetDefaults());
    }

    [Fact]
    public void GetDefaults_is_null_when_there_is_no_default()
    {
        var (s, _) = Make(A("a"));

        Assert.Equal(new AudioDefaults(null, null), s.GetDefaults());
    }

    [Fact]
    public void SetDefault_changes_media_only_and_returns_previous()
    {
        var (s, api) = Make(A("a", def: true, comm: true), A("tv"));

        var previous = s.SetDefault("tv");

        Assert.Equal(new AudioDefaults("a", "a"), previous);
        Assert.Equal(new[] { "Media:tv" }, api.Calls);
        Assert.Equal(new AudioDefaults("tv", "a"), s.GetDefaults());
    }

    [Fact]
    public void SetDefault_can_also_change_communications()
    {
        var (s, api) = Make(A("a", def: true, comm: true), A("tv"));

        s.SetDefault("tv", includeCommunications: true);

        Assert.Equal(new[] { "Media:tv", "Communications:tv" }, api.Calls);
    }

    [Fact]
    public void SetDefault_is_idempotent()
    {
        var (s, api) = Make(A("tv", def: true, comm: true));

        s.SetDefault("tv", includeCommunications: true);

        Assert.Empty(api.Calls);
    }

    [Fact]
    public void SetDefault_rejects_unknown_device()
    {
        var (s, _) = Make(A("a"));

        Assert.Throws<AudioDeviceNotFoundException>(() => s.SetDefault("x"));
    }

    [Theory]
    [InlineData(AudioDeviceState.NotPresent)]
    [InlineData(AudioDeviceState.Disabled)]
    [InlineData(AudioDeviceState.Unplugged)]
    public void SetDefault_rejects_inactive_device(AudioDeviceState state)
    {
        var (s, api) = Make(A("tv", state));

        Assert.Throws<InvalidOperationException>(() => s.SetDefault("tv"));
        Assert.Empty(api.Calls);
    }

    [Fact]
    public void Restore_puts_previous_defaults_back()
    {
        var (s, api) = Make(A("a", def: true, comm: true), A("tv"));
        var previous = s.SetDefault("tv", includeCommunications: true);
        api.Calls.Clear();

        var result = s.Restore(previous);

        Assert.Equal(new RestoreResult(true, true), result);
        Assert.Equal(new AudioDefaults("a", "a"), s.GetDefaults());
    }

    [Fact]
    public void Restore_skips_communications_when_snapshot_has_none()
    {
        var (s, api) = Make(A("a"), A("tv", def: true));

        var result = s.Restore(new AudioDefaults("a", null));

        Assert.Equal(new RestoreResult(true, false), result);
        Assert.Equal(new[] { "Media:a" }, api.Calls);
    }

    [Fact]
    public void Restore_ignores_device_that_disappeared_without_throwing()
    {
        var (s, api) = Make(A("tv", def: true), A("usb", AudioDeviceState.Unplugged));

        var result = s.Restore(new AudioDefaults("usb", "gone"));

        Assert.Equal(new RestoreResult(false, false), result);
        Assert.Empty(api.Calls);
    }

    [Fact]
    public void Restore_is_idempotent_when_already_restored()
    {
        var (s, api) = Make(A("a", def: true, comm: true));

        var result = s.Restore(new AudioDefaults("a", "a"));

        Assert.Equal(new RestoreResult(true, true), result);
        Assert.Empty(api.Calls);
    }
}
