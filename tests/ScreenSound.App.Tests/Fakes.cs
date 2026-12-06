using ScreenSound.Core.Audio;
using ScreenSound.Core.Displays;
using ScreenSound.Core.Modes;

namespace ScreenSound.App.Tests;

public class FakeDisplayApi : IDisplayApi
{
    public List<DisplayInfo> Displays { get; }
    public List<string> Calls { get; } = new();

    public FakeDisplayApi(params DisplayInfo[] displays) => Displays = displays.ToList();

    public IReadOnlyList<DisplayInfo> QueryAll() => Displays.ToList();

    public void Activate(string id) { Calls.Add($"activate:{id}"); Replace(id, d => d with { IsActive = true }); }

    public void Deactivate(string id) { Calls.Add($"deactivate:{id}"); Replace(id, d => d with { IsActive = false, IsPrimary = false }); }

    public void SetPrimary(string id)
    {
        Calls.Add($"primary:{id}");
        for (var i = 0; i < Displays.Count; i++)
            Displays[i] = Displays[i] with { IsPrimary = Displays[i].Id == id };
    }

    private void Replace(string id, Func<DisplayInfo, DisplayInfo> f)
    {
        var i = Displays.FindIndex(d => d.Id == id);
        Displays[i] = f(Displays[i]);
    }
}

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
