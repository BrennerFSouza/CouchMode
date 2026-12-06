using System.Windows;
using System.Windows.Controls;
using CouchMode.App.ViewModels;
using CouchMode.Core.Modes;

namespace CouchMode.App.Views;

/// <summary>Janela de configurações: páginas Modos (quadro 3) e Configurações (quadro 4).</summary>
public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _settings;
    private readonly ModeEditorViewModel _editor;
    private bool _showHidden;

    /// <summary>Disparado sempre que algo é gravado.</summary>
    public event Action<ModeSettings>? SettingsChanged;

    public SettingsWindow(SettingsViewModel settings, ModeEditorViewModel editor)
    {
        (_settings, _editor, _showHidden) = (settings, editor, settings.ShowHiddenDevices);
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 24);

        SettingsPage.DataContext = _settings;
        ModesPage.DataContext = _editor;
        VersionText.Text = $"CouchMode {GetType().Assembly.GetName().Version!.ToString(3)} · Código aberto, licença MIT";

        editor.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ModeEditorViewModel.Selected)) ShowDraft(); };
        editor.Saved += s => SettingsChanged?.Invoke(s);
        settings.Changed += s =>
        {
            SettingsChanged?.Invoke(s);
            // a lista de dispositivos mudou; só recarrega se não houver edição a perder
            if (s.Options.ShowHiddenDevices == _showHidden) return;
            _showHidden = s.Options.ShowHiddenDevices;
            if (!_editor.IsDirty) _editor.Load();
        };
        editor.Load();
        StateChanged += (_, _) => Root.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0);
    }

    public void ShowModes() => ModesNav.IsChecked = true;

    // árvore nova a cada aba: um ComboBox reaproveitado poderia levar a seleção de um modo para outro
    private void ShowDraft() => DraftHost.Content = new ContentControl
    {
        Content = _editor.Selected, ContentTemplate = (DataTemplate)FindResource("DraftTemplate"), Focusable = false,
    };

    private void OnModesPage(object sender, RoutedEventArgs e)
    {
        if (!_editor.IsDirty) _editor.Load();
    }

    private void OnSave(object sender, RoutedEventArgs e) => _editor.Save();
    private void OnRestore(object sender, RoutedEventArgs e) => _editor.RestoreDefault();
    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void OnMaximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
}
