using CouchMode.Core.Displays;
using CouchMode.Core.Modes;

namespace CouchMode.App.Services;

/// <summary>
/// Primeira execução sem modos: se existe exatamente uma tela real desativada, ela é a TV e
/// os modos TV e normal são criados em volta dela. Qualquer outro caso é ambíguo (devolve null).
/// </summary>
public static class FirstRunModes
{
    public static IReadOnlyList<Mode>? TryCreate(IReadOnlyList<DisplayInfo> displays)
    {
        var candidates = displays.Where(d => !d.IsActive && !d.IsVirtual).Take(2).ToList();
        if (candidates.Count != 1) return null;
        return Create(candidates[0]);
    }

    /// <summary>Os modos de fábrica em volta da tela da TV.</summary>
    public static IReadOnlyList<Mode> Create(DisplayInfo tv) =>
    [
        new Mode("tv", "Modo TV", [new DisplayRule(tv.Id, tv.Name, DisplayAction.On)], null,
            new AudioTarget(AudioTargetKind.Device, null, tv.Name)),
        new Mode("normal", "Modo normal", [new DisplayRule(tv.Id, tv.Name, DisplayAction.Off)], null,
            new AudioTarget(AudioTargetKind.Previous)),
    ];
}
