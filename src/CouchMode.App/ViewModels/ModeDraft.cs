using CouchMode.Core.Modes;

namespace CouchMode.App.ViewModels;

public sealed record PrimaryChoice(string? Id, string Label)
{
    public override string ToString() => Label;
}

public sealed record AudioChoice(string Label, AudioTarget Target)
{
    public override string ToString() => Label;
}

/// <summary>Uma tela dentro de um modo em edição.</summary>
public sealed class DisplayRow(
    string id, string name, DisplayAction action, bool isActiveNow, bool isMissing, bool isVirtual, string icon) : Observable
{
    private DisplayAction _action = action;

    public string Id { get; } = id;
    public string Name { get; } = name;
    public bool IsMissing { get; } = isMissing;
    public bool IsVirtual { get; } = isVirtual;
    public string Icon { get; } = icon;

    public DisplayAction Action
    {
        get => _action;
        set { if (Set(ref _action, value)) { Raise(nameof(Description)); Changed?.Invoke(); } }
    }

    public string Description => IsMissing ? "Não detectada" : Action switch
    {
        DisplayAction.On => isActiveNow ? "Fica ligada" : "Será ligada, estendida à esquerda",
        DisplayAction.Off => "Será desligada",
        _ => "Fica como está",
    };

    internal event Action? Changed;
}

/// <summary>Um modo em edição; nada é gravado até Salvar.</summary>
public sealed class ModeDraft : Observable
{
    private const string KeepPrimaryLabel = "Manter a atual";

    public ModeDraft(string id, string name, IReadOnlyList<DisplayRow> rows, IReadOnlyList<AudioChoice> choices)
    {
        (Id, Name, Rows, _audioChoices) = (id, name, rows, choices.ToList());
        _audio = _audioChoices[0];
        foreach (var row in rows) row.Changed += OnRowChanged;
    }

    public string Id { get; }
    public string Name { get; }
    public IReadOnlyList<DisplayRow> Rows { get; }

    /// <summary>Preenchido só no Modo TV: o modo que roda ao sair dele.</summary>
    public ModeDraft? ExitDraft { get; internal set; }
    public bool IsTv => ExitDraft is not null;

    internal event Action? Edited;

    public IReadOnlyList<PrimaryChoice> PrimaryChoices =>
    [
        new(null, KeepPrimaryLabel),
        .. Rows.Where(r => r.Action != DisplayAction.Off && !r.IsMissing).Select(r => new PrimaryChoice(r.Id, r.Name)),
    ];

    private string? _primaryId;
    public string? PrimaryId
    {
        get => _primaryId;
        set { if (Set(ref _primaryId, value)) { Raise(nameof(Primary)); Edited?.Invoke(); } }
    }

    /// <summary>Para o ComboBox; ele escreve null ao trocar a lista, o que não é uma escolha.</summary>
    public PrimaryChoice? Primary
    {
        get => PrimaryChoices.FirstOrDefault(c => c.Id == _primaryId) ?? PrimaryChoices[0];
        set { if (value is not null) PrimaryId = value.Id; }
    }

    private List<AudioChoice> _audioChoices;
    public IReadOnlyList<AudioChoice> AudioChoices => _audioChoices;

    private AudioChoice _audio;
    public AudioChoice Audio
    {
        get => _audio;
        set { if (value is not null && Set(ref _audio, value)) { Raise(nameof(AudioNoteTitle)); Raise(nameof(AudioNote)); Edited?.Invoke(); } }
    }

    public string AudioNoteTitle => Audio.Target.Kind == AudioTargetKind.Previous ? "Restaura o som anterior" : "Nada a restaurar";

    public string AudioNote => Audio.Target.Kind switch
    {
        AudioTargetKind.Previous => "Volta para a saída que estava em uso antes do Modo TV.",
        AudioTargetKind.Device => "Este modo usa sempre a saída escolhida acima.",
        _ => "Este modo não mexe no som.",
    };

    /// <summary>Seleciona a opção que corresponde ao alvo, guardando o alvo exatamente como veio.</summary>
    internal void SelectAudio(AudioTarget target)
    {
        var choices = _audioChoices.ToList();
        var index = choices.FindIndex(c => Matches(c.Target, target));
        if (index < 0)
        {
            index = choices.Count;
            choices.Add(new AudioChoice(target.DeviceName ?? target.DeviceId ?? "Saída ausente", target));
        }
        else choices[index] = choices[index] with { Target = target };

        _audioChoices = choices;
        Raise(nameof(AudioChoices));
        Audio = choices[index];
    }

    private static bool Matches(AudioTarget option, AudioTarget saved)
    {
        if (option.Kind != saved.Kind) return false;
        if (saved.Kind != AudioTargetKind.Device) return true;
        if (saved.DeviceId is not null && option.DeviceId == saved.DeviceId) return true;
        // mesmo critério do ModeService: nome exato ou nome seguido do driver
        return saved.DeviceName is { } name && option.DeviceName is { } other
            && (other == name || other.StartsWith(name + " (", StringComparison.Ordinal));
    }

    private void OnRowChanged()
    {
        if (_primaryId is not null && PrimaryChoices.All(c => c.Id != _primaryId)) PrimaryId = null;
        Raise(nameof(PrimaryChoices));
        Raise(nameof(Primary));
        Edited?.Invoke();
    }
}
