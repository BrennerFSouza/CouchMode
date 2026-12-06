using System.ComponentModel;
using System.Runtime.InteropServices;
using static ScreenSound.Core.Displays.Ccd.NativeMethods;

namespace ScreenSound.Core.Displays.Ccd;

/// <summary>Implementação real sobre a API CCD do Windows (QueryDisplayConfig / SetDisplayConfig).</summary>
public sealed class CcdDisplayApi : IDisplayApi
{
    private sealed record Target(Luid Adapter, uint TargetId, string Id, string Name);

    public IReadOnlyList<DisplayInfo> QueryAll()
    {
        var (allPaths, _) = Query(QDC_ALL_PATHS);
        var (activePaths, activeModes) = Query(QDC_ONLY_ACTIVE_PATHS);

        var result = new List<DisplayInfo>();
        foreach (var t in Targets(allPaths))
        {
            var active = activePaths.FirstOrDefault(p => SameTarget(p, t) && (p.Flags & PATH_ACTIVE) != 0);
            var isActive = (active.Flags & PATH_ACTIVE) != 0;
            var isPrimary = isActive && SourcePosition(active, activeModes) is (0, 0);
            result.Add(new DisplayInfo(t.Id, t.Name, isActive, isPrimary,
                VirtualDisplayDetector.IsVirtual(t.Id, t.Name)));
        }
        return result;
    }

    public void Activate(string id)
    {
        var (allPaths, _) = Query(QDC_ALL_PATHS);
        var (active, modes) = Query(QDC_ONLY_ACTIVE_PATHS);
        var target = Resolve(allPaths, id);

        var usedSources = active.Select(p => (p.Source.AdapterId.Low, p.Source.AdapterId.High, p.Source.Id)).ToHashSet();
        PathInfo? found = allPaths.Where(p => SameTarget(p, target))
            .Where(p => !usedSources.Contains((p.Source.AdapterId.Low, p.Source.AdapterId.High, p.Source.Id)))
            .Cast<PathInfo?>().FirstOrDefault();
        var candidate = found ?? throw new InvalidOperationException("Nenhum caminho de vídeo livre para ativar esta tela.");

        // Mantém modos das telas atuais; a nova vai sem modo e o Windows escolhe (à direita); em seguida `MoveLeftOfOthers` a leva para a esquerda de todas.
        var (kept, keptModes) = Remap(active, modes);
        var newPath = Clean(candidate) with { Flags = candidate.Flags | PATH_ACTIVE };
        Apply(kept.Append(newPath).ToArray(), keptModes, SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_ALLOW_CHANGES);

        MoveLeftOfOthers(target);
    }

    /// <summary>O Windows põe a tela nova à direita; no layout físico a TV fica na ponta esquerda.</summary>
    private static void MoveLeftOfOthers(Target target)
    {
        var (paths, modes) = Query(QDC_ONLY_ACTIVE_PATHS);
        var mine = paths.Where(p => SameTarget(p, target) && p.Source.ModeInfoIdx != INVALID_IDX).Cast<PathInfo?>().FirstOrDefault();
        if (mine is not { } path || modes[path.Source.ModeInfoIdx].InfoType != MODE_SOURCE) return;

        var others = paths
            .Where(p => !SameTarget(p, target) && p.Source.ModeInfoIdx != INVALID_IDX && modes[p.Source.ModeInfoIdx].InfoType == MODE_SOURCE)
            .Select(p => modes[p.Source.ModeInfoIdx].Mode)
            .Select(m => new ScreenRect(m.X, m.Y, (int)m.Width, (int)m.Height))
            .ToList();
        if (others.Count == 0) return;

        ref var mode = ref modes[path.Source.ModeInfoIdx];
        (mode.Mode.X, mode.Mode.Y) = DisplayLayout.PlaceLeftOfAll(others, (int)mode.Mode.Width);
        Apply(paths, modes, SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_ALLOW_CHANGES);
    }

    public void Deactivate(string id)
    {
        var (allPaths, _) = Query(QDC_ALL_PATHS);
        var (paths, modes) = Query(QDC_ONLY_ACTIVE_PATHS);
        var target = Resolve(allPaths, id);

        var kept = paths.Where(p => !SameTarget(p, target)).ToArray();
        var (newPaths, newModes) = Remap(kept, modes);
        Apply(newPaths, newModes, SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_ALLOW_CHANGES | SDC_SAVE_TO_DATABASE);
    }

    public void SetPrimary(string id)
    {
        var (allPaths, _) = Query(QDC_ALL_PATHS);
        var (paths, modes) = Query(QDC_ONLY_ACTIVE_PATHS);
        var target = Resolve(allPaths, id);

        var chosen = paths.First(p => SameTarget(p, target));
        var (dx, dy) = SourcePosition(chosen, modes) ?? throw new InvalidOperationException("Tela sem modo ativo.");

        // Desloca todas as origens para que a tela escolhida fique em (0,0).
        foreach (var p in paths)
        {
            if (p.Source.ModeInfoIdx == INVALID_IDX) continue;
            ref var m = ref modes[p.Source.ModeInfoIdx];
            if (m.InfoType != MODE_SOURCE) continue;
            m.Mode.X -= dx;
            m.Mode.Y -= dy;
        }
        Apply(paths, modes, SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_ALLOW_CHANGES | SDC_SAVE_TO_DATABASE);
    }

    // ---- auxiliares ----

    private static void Apply(PathInfo[] paths, ModeInfo[]? modes, uint flags)
    {
        var modeCount = (uint)(modes?.Length ?? 0);
        Check(SetDisplayConfig((uint)paths.Length, paths, modeCount, modes, flags | SDC_VALIDATE));
        Check(SetDisplayConfig((uint)paths.Length, paths, modeCount, modes, flags | SDC_APPLY));
    }

    private static void Check(int code)
    {
        if (code != ERROR_SUCCESS)
            throw new Win32Exception(code, $"SetDisplayConfig falhou (código {code}).");
    }

    private static (PathInfo[] Paths, ModeInfo[] Modes) Query(uint flags)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            Check(GetDisplayConfigBufferSizes(flags, out var np, out var nm));
            var paths = new PathInfo[np];
            var modes = new ModeInfo[nm];
            var rc = QueryDisplayConfig(flags, ref np, paths, ref nm, modes, IntPtr.Zero);
            if (rc == ERROR_INSUFFICIENT_BUFFER) continue;
            Check(rc);
            return (paths.Take((int)np).ToArray(), modes.Take((int)nm).ToArray());
        }
        throw new InvalidOperationException("QueryDisplayConfig não estabilizou.");
    }

    private static List<Target> Targets(PathInfo[] allPaths)
    {
        var seen = new HashSet<(uint, int, uint)>();
        var list = new List<Target>();
        foreach (var p in allPaths.Where(p => p.Target.TargetAvailable != 0))
        {
            if (!seen.Add((p.Target.AdapterId.Low, p.Target.AdapterId.High, p.Target.Id))) continue;
            var info = new TargetDeviceName
            {
                HeaderType = DEVICE_INFO_GET_TARGET_NAME,
                HeaderSize = (uint)Marshal.SizeOf<TargetDeviceName>(),
                HeaderAdapterId = p.Target.AdapterId,
                HeaderId = p.Target.Id,
            };
            var ok = DisplayConfigGetDeviceInfo(ref info) == ERROR_SUCCESS;
            var path = ok ? info.MonitorDevicePath : "";
            var name = ok ? info.MonitorFriendlyDeviceName : "";
            var id = string.IsNullOrEmpty(path) ? $"{p.Target.AdapterId.High:x}-{p.Target.AdapterId.Low:x}-{p.Target.Id}" : path;
            list.Add(new Target(p.Target.AdapterId, p.Target.Id, id, string.IsNullOrWhiteSpace(name) ? $"Tela {p.Target.Id}" : name));
        }
        return list;
    }

    private static Target Resolve(PathInfo[] allPaths, string id) =>
        Targets(allPaths).FirstOrDefault(t => t.Id == id) ?? throw new DisplayNotFoundException(id);

    private static bool SameTarget(PathInfo p, Target t) =>
        p.Target.Id == t.TargetId && p.Target.AdapterId.Low == t.Adapter.Low && p.Target.AdapterId.High == t.Adapter.High;

    private static (int X, int Y)? SourcePosition(PathInfo p, ModeInfo[] modes)
    {
        if (p.Source.ModeInfoIdx == INVALID_IDX || p.Source.ModeInfoIdx >= modes.Length) return null;
        var m = modes[p.Source.ModeInfoIdx];
        return m.InfoType == MODE_SOURCE ? (m.Mode.X, m.Mode.Y) : null;
    }

    private static PathInfo Clean(PathInfo p)
    {
        p.Source.ModeInfoIdx = INVALID_IDX;
        p.Target.ModeInfoIdx = INVALID_IDX;
        return p;
    }

    /// <summary>Copia só os modos usados pelos caminhos mantidos e recalcula os índices.</summary>
    private static (PathInfo[], ModeInfo[]) Remap(PathInfo[] kept, ModeInfo[] modes)
    {
        var newModes = new List<ModeInfo>();
        var map = new Dictionary<uint, uint>();
        uint Move(uint idx)
        {
            if (idx == INVALID_IDX || idx >= modes.Length) return INVALID_IDX;
            if (!map.TryGetValue(idx, out var n))
            {
                n = (uint)newModes.Count;
                newModes.Add(modes[idx]);
                map[idx] = n;
            }
            return n;
        }
        var result = kept.ToArray();
        for (var i = 0; i < result.Length; i++)
        {
            result[i].Source.ModeInfoIdx = Move(result[i].Source.ModeInfoIdx);
            result[i].Target.ModeInfoIdx = Move(result[i].Target.ModeInfoIdx);
        }
        return (result, newModes.ToArray());
    }
}
