using CouchMode.App.Services;
using CouchMode.Core.Modes;

namespace CouchMode.App.ViewModels;

/// <summary>Chaves da página Configurações: cada mudança é gravada na hora.</summary>
public class SettingsViewModel(ModeSettingsStore store, StartupService? startup = null) : Observable
{
    private ModeOptions _options = store.Load().Options;

    /// <summary>Disparado depois de gravar, com a config completa.</summary>
    public event Action<ModeSettings>? Changed;

    /// <summary>Fica no registro do Windows, não no config.json.</summary>
    public bool StartWithWindows
    {
        get => startup?.IsEnabled ?? false;
        set { startup?.SetEnabled(value); Raise(nameof(StartWithWindows)); }
    }

    public bool Notify { get => _options.Notify; set => Save(o => o with { Notify = value }); }

    public bool ChangeCommunications
    {
        get => _options.ChangeCommunications;
        set => Save(o => o with { ChangeCommunications = value });
    }

    public bool ShowHiddenDevices
    {
        get => _options.ShowHiddenDevices;
        set => Save(o => o with { ShowHiddenDevices = value });
    }

    private void Save(Func<ModeOptions, ModeOptions> change)
    {
        // relê o arquivo para não desfazer modos salvos pela outra página
        var settings = store.Load();
        var options = change(settings.Options);
        if (options == settings.Options) return;
        settings = settings with { Options = options };
        store.Save(settings);
        _options = options;
        Raise(nameof(Notify)); Raise(nameof(ChangeCommunications)); Raise(nameof(ShowHiddenDevices));
        Changed?.Invoke(settings);
    }
}
