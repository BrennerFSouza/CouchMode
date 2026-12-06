using CouchMode.App.Services;
using CouchMode.Core.Audio;
using CouchMode.Core.Displays;
using CouchMode.Core.Modes;

namespace CouchMode.App.ViewModels;

/// <summary>Página Modos: telas, principal e áudio de cada modo.</summary>
public class ModeEditorViewModel(
    DisplayService displays, AudioService audio, ModeSettingsStore settingsStore, ModeStateStore stateStore) : Observable
{
    private static readonly Mode[] Blank =
    [
        new("tv", "Modo TV", [], null, new AudioTarget(AudioTargetKind.Keep)),
        new("normal", "Modo normal", [], null, new AudioTarget(AudioTargetKind.Previous)),
    ];

    private IReadOnlyList<ModeDraft> _modes = [];
    public IReadOnlyList<ModeDraft> Modes { get => _modes; private set => Set(ref _modes, value); }

    private ModeDraft? _selected;
    public ModeDraft Selected
    {
        get => _selected!;
        set { if (value is not null && Set(ref _selected, value)) Message = null; }
    }

    private string? _message;
    public string? Message { get => _message; private set => Set(ref _message, value); }

    public bool IsDirty { get; private set; }

    public event Action<ModeSettings>? Saved;

    public void Load()
    {
        var settings = settingsStore.Load();
        var all = displays.List(includeVirtual: true);
        var outputs = audio.List(settings.Options.ShowHiddenDevices);
        var modes = settings.Modes.Count > 0 ? settings.Modes : Blank;
        var tvIds = modes.SelectMany(m => m.Displays).Where(r => r.Action != DisplayAction.Keep).Select(r => r.DisplayId).ToHashSet();
        var selectedId = _selected?.Id;

        var drafts = modes.Select(m => Draft(m, all, outputs, settings.Options.ShowHiddenDevices, tvIds)).ToList();
        // "Ao sair do Modo TV" é o áudio do Modo normal, editado na aba da TV
        if (drafts.FirstOrDefault(d => d.Id == "tv") is { } tvDraft) tvDraft.ExitDraft = drafts.FirstOrDefault(d => d.Id == "normal");
        Modes = drafts;
        _selected = null;
        Selected = Modes.FirstOrDefault(m => m.Id == selectedId) ?? Modes[0];
        IsDirty = false;
        Message = null;
    }

    /// <summary>Grava os modos; devolve false (com o motivo em <see cref="Message"/>) se algum for inválido.</summary>
    public bool Save()
    {
        foreach (var draft in Modes)
        {
            var real = draft.Rows.Where(r => !r.IsMissing && !r.IsVirtual).ToList();
            if (real.Count > 0 && real.All(r => r.Action == DisplayAction.Off))
            {
                Message = $"O {draft.Name} desligaria todas as telas. Deixe pelo menos uma ligada ou como está.";
                return false;
            }
        }

        var settings = settingsStore.Load() with { Modes = Modes.Select(ToMode).ToList() };
        settingsStore.Save(settings);

        // sem nenhum modo que restaure, o áudio lembrado ficaria velho para sempre
        var state = stateStore.Load();
        if (state.RememberedAudio is not null && settings.Modes.All(m => m.Audio.Kind != AudioTargetKind.Previous))
            stateStore.Save(state with { RememberedAudio = null });

        IsDirty = false;
        Message = "Modos salvos.";
        Saved?.Invoke(settings);
        return true;
    }

    /// <summary>Recarrega na tela a regra de fábrica do modo selecionado; ainda é preciso Salvar.</summary>
    public void RestoreDefault()
    {
        var all = displays.List();
        var tv = FindTv(all);
        var factory = tv is null ? null : FirstRunModes.Create(tv).FirstOrDefault(m => m.Id == Selected.Id);
        if (factory is null)
        {
            Message = "Não sei qual tela é a TV. Escolha o que cada tela faz e salve.";
            return;
        }

        foreach (var row in Selected.Rows)
            row.Action = factory.Displays.FirstOrDefault(r => r.DisplayId == row.Id)?.Action ?? DisplayAction.Keep;
        Selected.PrimaryId = null;
        Selected.SelectAudio(factory.Audio);
        Message = "Padrão carregado. Clique em Salvar para valer.";
    }

    /// <summary>A TV é a tela que os modos salvos ligam ou desligam; sem isso, a única desativada.</summary>
    private DisplayInfo? FindTv(IReadOnlyList<DisplayInfo> all)
    {
        var modes = settingsStore.Load().Modes;
        var rule = modes.Where(m => m.Id == "tv").SelectMany(m => m.Displays).FirstOrDefault(r => r.Action == DisplayAction.On)
            ?? modes.Where(m => m.Id == "normal").SelectMany(m => m.Displays).FirstOrDefault(r => r.Action == DisplayAction.Off);
        var found = rule is null ? null : Resolve(all, rule);
        if (found is not null) return found;
        return all.Where(d => !d.IsActive).Take(2).ToList() is [var only] ? only : null;
    }

    private static DisplayInfo? Resolve(IReadOnlyList<DisplayInfo> all, DisplayRule rule) =>
        all.FirstOrDefault(d => d.Id == rule.DisplayId)
        ?? (all.Where(d => d.Name == rule.DisplayName).Take(2).ToList() is [var one] ? one : null);

    private ModeDraft Draft(
        Mode mode, IReadOnlyList<DisplayInfo> all, IReadOnlyList<AudioDeviceInfo> outputs, bool showHidden, HashSet<string> tvIds)
    {
        var rules = mode.Displays.Select(r => (Rule: r, Display: Resolve(all, r))).ToList();
        var rows = new List<DisplayRow>();
        foreach (var d in all)
        {
            var rule = rules.FirstOrDefault(x => x.Display?.Id == d.Id).Rule;
            if (d.IsVirtual && !showHidden && rule is null) continue;
            var icon = tvIds.Contains(d.Id) ? "tv" : "monitor";
            rows.Add(new DisplayRow(d.Id, d.Name, rule?.Action ?? DisplayAction.Keep, d.IsActive, false, d.IsVirtual, icon));
        }
        rows.AddRange(rules.Where(x => x.Display is null).Select(x =>
            new DisplayRow(x.Rule.DisplayId, x.Rule.DisplayName, x.Rule.Action, false, true, false, "tv")));

        var choices = new List<AudioChoice>
        {
            new("Saída anterior", new AudioTarget(AudioTargetKind.Previous)),
            new("Não mexer", new AudioTarget(AudioTargetKind.Keep)),
        };
        choices.AddRange(outputs.Select(o => new AudioChoice(o.Name, new AudioTarget(AudioTargetKind.Device, o.Id, o.Name))));
        // a saída de uma TV desligada ainda não existe: oferece pelo nome da tela
        choices.AddRange(all
            .Where(d => !d.IsActive && !d.IsVirtual && !outputs.Any(o => o.Name == d.Name || o.Name.StartsWith(d.Name + " (")))
            .Select(d => new AudioChoice(d.Name, new AudioTarget(AudioTargetKind.Device, null, d.Name))));

        var draft = new ModeDraft(mode.Id, mode.Name, rows, choices);
        draft.PrimaryId = mode.PrimaryDisplayId is not { } primary ? null
            : Resolve(all, new DisplayRule(primary,
                mode.Displays.FirstOrDefault(r => r.DisplayId == primary)?.DisplayName ?? primary, DisplayAction.Keep))?.Id ?? primary;
        draft.SelectAudio(mode.Audio);
        draft.Edited += () => { IsDirty = true; Message = null; };
        return draft;
    }

    private static Mode ToMode(ModeDraft draft) => new(
        draft.Id, draft.Name,
        draft.Rows.Where(r => r.Action != DisplayAction.Keep || r.Id == draft.PrimaryId)
            .Select(r => new DisplayRule(r.Id, r.Name, r.Action)).ToList(),
        draft.PrimaryId, draft.Audio.Target);
}
