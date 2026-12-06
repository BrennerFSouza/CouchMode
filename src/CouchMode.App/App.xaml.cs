using System.IO;
using System.Windows;
using Microsoft.Win32;
using CouchMode.App.Services;
using CouchMode.App.ViewModels;
using CouchMode.App.Views;
using CouchMode.Core.Audio;
using CouchMode.Core.Audio.Com;
using CouchMode.Core.Displays;
using CouchMode.Core.Displays.Ccd;
using CouchMode.Core.Modes;

namespace CouchMode.App;

public partial class App : Application
{
    private SingleInstance? _instance;
    private TrayController? _tray;
    private PanelViewModel? _vm;
    private SettingsWindow? _settings;
    private Func<SettingsWindow>? _openSettings;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _instance = SingleInstance.TryStart();
        if (_instance is null) { Shutdown(); return; }

        // --theme=light|dark força o tema (para conferir o visual); sem ele, segue o Windows
        var forced = e.Args.FirstOrDefault(a => a.StartsWith("--theme="))?["--theme=".Length..];
        AppTheme Theme() => forced switch { "light" => AppTheme.Light, "dark" => AppTheme.Dark, _ => ThemeService.Current() };
        ApplyTheme(Theme());
        SystemEvents.UserPreferenceChanged += (_, _) => Dispatcher.Invoke(() => ApplyTheme(Theme()));

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(appData, "CouchMode");
        LegacyConfig.Migrate(Path.Combine(appData, "ScreenSound"), dir);
        var settingsStore = new ModeSettingsStore(Path.Combine(dir, "config.json"));
        var stateStore = new ModeStateStore(Path.Combine(dir, "state.json"));
        var displays = new DisplayService(new CcdDisplayApi());
        var audio = new AudioService(new CoreAudioApi());

        var settings = settingsStore.Load();
        if (settings.Modes.Count == 0 && FirstRunModes.TryCreate(displays.List()) is { } created)
        {
            settings = settings with { Modes = created };
            settingsStore.Save(settings);
        }

        var modeService = new ModeService(displays, audio, stateStore, new SystemDelay(), settings.Options);
        _vm = new PanelViewModel(displays, audio, modeService, stateStore, settings.Modes);
        await _vm.RefreshAsync();

        var panel = new PanelWindow(_vm);
        panel.SettingsRequested += OpenSettings;
        _tray = new TrayController(_vm, panel, OpenSettings, () => Shutdown());
        var startup = new StartupService(new WindowsStartupRegistry(), Environment.ProcessPath!, File.Exists);
        startup.RepairPath();
        _openSettings = () => new SettingsWindow(
            new SettingsViewModel(settingsStore, startup),
            new ModeEditorViewModel(displays, audio, settingsStore, stateStore));
        _vm.ModeApplied += (mode, result) =>
        {
            var current = _vm.Outputs.FirstOrDefault(o => o.IsCurrent)?.Name;
            if (NotificationMessages.For(mode, result, current, modeService.Options.Notify) is { } notice) _tray.Notify(notice);
        };
        SystemEvents.DisplaySettingsChanged += async (_, _) => await Dispatcher.InvokeAsync(() => _vm.RefreshAsync()).Task.Unwrap();
        // --settings[=modes] abre a janela já ao iniciar (para conferir o visual)
        if (e.Args.FirstOrDefault(a => a.StartsWith("--settings")) is { } flag)
        {
            OpenSettings();
            if (flag.EndsWith("=modes")) _settings!.ShowModes();
        }
        _instance.Listen(() => Dispatcher.Invoke(() => _tray.OpenPanel(nearCursor: false)));
    }

    private void OpenSettings()
    {
        if (_settings is { IsLoaded: true }) { _settings.WindowState = WindowState.Normal; _settings.Activate(); return; }
        _settings = _openSettings!();
        _settings.SettingsChanged += async s => await _vm!.ApplySettingsAsync(s);
        _settings.Show();
        _settings.Activate();
    }

    private void ApplyTheme(AppTheme theme)
    {
        var uri = new Uri($"Themes/{(theme == AppTheme.Dark ? "Dark" : "Light")}.xaml", UriKind.Relative);
        Resources.MergedDictionaries[1] = new ResourceDictionary { Source = uri };
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
