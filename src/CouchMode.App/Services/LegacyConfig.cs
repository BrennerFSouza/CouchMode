using System.IO;

namespace CouchMode.App.Services;

/// <summary>O app se chamava ScreenSound: traz a config da pasta antiga, que fica intacta (ADR 0008).</summary>
public static class LegacyConfig
{
    public static void Migrate(string oldDir, string newDir)
    {
        if (Directory.Exists(newDir) || !Directory.Exists(oldDir)) return;
        Directory.CreateDirectory(newDir);
        foreach (var name in new[] { "config.json", "state.json" })
        {
            var source = Path.Combine(oldDir, name);
            if (File.Exists(source)) File.Copy(source, Path.Combine(newDir, name));
        }
    }
}
