using Microsoft.Win32;

namespace CouchMode.App.Services;

public sealed class WindowsStartupRegistry : IStartupRegistry
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string Name = "CouchMode";

    public string? Command
    {
        get => Read(RunKey) as string;
        set => Write(RunKey, value, RegistryValueKind.String);
    }

    public byte[]? Approval
    {
        get => Read(ApprovedKey) as byte[];
        set => Write(ApprovedKey, value, RegistryValueKind.Binary);
    }

    private static object? Read(string path)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValue(Name);
    }

    private static void Write(string path, object? value, RegistryValueKind kind)
    {
        using var key = Registry.CurrentUser.CreateSubKey(path);
        if (value is null) key.DeleteValue(Name, throwOnMissingValue: false);
        else key.SetValue(Name, value, kind);
    }
}
