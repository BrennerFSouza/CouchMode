using System.Runtime.InteropServices;

namespace ScreenSound.Core.Displays.Ccd;

[StructLayout(LayoutKind.Sequential)]
internal struct Luid
{
    public uint Low;
    public int High;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PathSourceInfo
{
    public Luid AdapterId;
    public uint Id;
    public uint ModeInfoIdx;
    public uint StatusFlags;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PathTargetInfo
{
    public Luid AdapterId;
    public uint Id;
    public uint ModeInfoIdx;
    public uint OutputTechnology;
    public uint Rotation;
    public uint Scaling;
    public uint RefreshNumerator;
    public uint RefreshDenominator;
    public uint ScanLineOrdering;
    public int TargetAvailable;
    public uint StatusFlags;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PathInfo
{
    public PathSourceInfo Source;
    public PathTargetInfo Target;
    public uint Flags;
}

/// <summary>União de 48 bytes; só o modo de origem (posição) é lido/escrito.</summary>
[StructLayout(LayoutKind.Explicit, Size = 48)]
internal struct ModeUnion
{
    [FieldOffset(0)] public uint Width;
    [FieldOffset(4)] public uint Height;
    [FieldOffset(12)] public int X;
    [FieldOffset(16)] public int Y;
}

[StructLayout(LayoutKind.Sequential)]
internal struct ModeInfo
{
    public uint InfoType;
    public uint Id;
    public Luid AdapterId;
    public ModeUnion Mode;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct TargetDeviceName
{
    public uint HeaderType;
    public uint HeaderSize;
    public Luid HeaderAdapterId;
    public uint HeaderId;
    public uint Flags;
    public uint OutputTechnology;
    public ushort EdidManufactureId;
    public ushort EdidProductCodeId;
    public uint ConnectorInstance;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string MonitorFriendlyDeviceName;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string MonitorDevicePath;
}

internal static class NativeMethods
{
    public const uint QDC_ALL_PATHS = 0x1;
    public const uint QDC_ONLY_ACTIVE_PATHS = 0x2;

    public const uint PATH_ACTIVE = 0x1;
    public const uint INVALID_IDX = 0xFFFFFFFF;
    public const uint MODE_SOURCE = 1;
    public const uint MODE_TARGET = 2;
    public const uint DEVICE_INFO_GET_TARGET_NAME = 2;

    public const uint SDC_TOPOLOGY_EXTEND = 0x4;
    public const uint SDC_TOPOLOGY_SUPPLIED = 0x10;
    public const uint SDC_USE_SUPPLIED_DISPLAY_CONFIG = 0x20;
    public const uint SDC_VALIDATE = 0x40;
    public const uint SDC_APPLY = 0x80;
    public const uint SDC_SAVE_TO_DATABASE = 0x200;
    public const uint SDC_ALLOW_CHANGES = 0x400;

    public const int ERROR_SUCCESS = 0;
    public const int ERROR_INSUFFICIENT_BUFFER = 122;

    [DllImport("user32.dll")]
    public static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPaths, out uint numModes);

    [DllImport("user32.dll")]
    public static extern int QueryDisplayConfig(uint flags, ref uint numPaths, [Out] PathInfo[] paths,
        ref uint numModes, [Out] ModeInfo[] modes, IntPtr currentTopologyId);

    [DllImport("user32.dll")]
    public static extern int SetDisplayConfig(uint numPaths, [In] PathInfo[]? paths,
        uint numModes, [In] ModeInfo[]? modes, uint flags);

    [DllImport("user32.dll")]
    public static extern int DisplayConfigGetDeviceInfo(ref TargetDeviceName request);
}
