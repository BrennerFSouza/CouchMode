using System.Runtime.InteropServices;

namespace ScreenSound.Core.Audio.Com;

/// <summary>Implementação real sobre o Core Audio (IMMDeviceEnumerator + IPolicyConfig).</summary>
public sealed class CoreAudioApi : IAudioApi
{
    private const int ERender = 0;
    private const int ERoleConsole = 0, ERoleMultimedia = 1, ERoleCommunications = 2;
    private const int StateMaskAll = 0xF;
    private const ushort VtLpwstr = 31;
    private static readonly PropertyKey FriendlyName =
        new() { FormatId = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), PropertyId = 14 };

    private static IMMDeviceEnumerator NewEnumerator() =>
        (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(CoreAudioGuids.MMDeviceEnumeratorClsid)!)!;

    public IReadOnlyList<AudioDeviceInfo> QueryRenderDevices()
    {
        var enumerator = NewEnumerator();
        var defMedia = DefaultId(enumerator, ERoleMultimedia);
        var defComm = DefaultId(enumerator, ERoleCommunications);

        enumerator.EnumAudioEndpoints(ERender, StateMaskAll, out var collection);
        collection.GetCount(out var count);

        var result = new List<AudioDeviceInfo>();
        for (uint i = 0; i < count; i++)
        {
            collection.Item(i, out var device);
            device.GetId(out var id);
            device.GetState(out var state);
            var name = ReadName(device) ?? id;
            result.Add(new AudioDeviceInfo(id, name, MapState(state), id == defMedia, id == defComm,
                VirtualAudioDetector.IsVirtual(id, name)));
        }
        return result;
    }

    public void SetDefault(string id, AudioRole role)
    {
        var policy = (IPolicyConfig)Activator.CreateInstance(Type.GetTypeFromCLSID(CoreAudioGuids.PolicyConfigClsid)!)!;
        if (role == AudioRole.Media)
        {
            policy.SetDefaultEndpoint(id, ERoleConsole);
            policy.SetDefaultEndpoint(id, ERoleMultimedia);
        }
        else
        {
            policy.SetDefaultEndpoint(id, ERoleCommunications);
        }
    }

    private static string? DefaultId(IMMDeviceEnumerator enumerator, int role)
    {
        try
        {
            enumerator.GetDefaultAudioEndpoint(ERender, role, out var device);
            device.GetId(out var id);
            return id;
        }
        catch (COMException) { return null; } // sem saída padrão (ex.: nenhuma ativa)
    }

    private static string? ReadName(IMMDevice device)
    {
        try
        {
            device.OpenPropertyStore(0 /* STGM_READ */, out var store);
            var key = FriendlyName;
            store.GetValue(ref key, out var value);
            try { return value.Vt == VtLpwstr ? Marshal.PtrToStringUni(value.PointerValue) : null; }
            finally { NativeMethods.PropVariantClear(ref value); }
        }
        catch (COMException) { return null; }
    }

    private static AudioDeviceState MapState(int state) => state switch
    {
        1 => AudioDeviceState.Active,
        2 => AudioDeviceState.Disabled,
        4 => AudioDeviceState.NotPresent,
        8 => AudioDeviceState.Unplugged,
        _ => AudioDeviceState.NotPresent,
    };
}
