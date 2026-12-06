using System.Windows;
using System.Windows.Controls;
using H.NotifyIcon;
using H.NotifyIcon.Core;
using ScreenSound.App.Controls;
using ScreenSound.App.ViewModels;
using ScreenSound.App.Views;
using ScreenSound.Core.Modes;

namespace ScreenSound.App.Services;

/// <summary>Ícone da bandeja: clique abre o painel, botão direito mostra o menu, balão avisa a troca de modo.</summary>
public sealed class TrayController : IDisposable
{
    private readonly TaskbarIcon _icon;
    private readonly PanelViewModel _vm;
    private readonly PanelWindow _panel;
    private readonly ContextMenu _menu;

    public TrayController(PanelViewModel vm, PanelWindow panel, Action openSettings, Action exit)
    {
        _vm = vm;
        _panel = panel;
        _menu = new ContextMenu { Style = (Style)Application.Current.FindResource("ScreenContextMenu") };
        _menu.Opened += (_, _) => RebuildMenu(openSettings, exit);

        using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/ScreenSound.ico")).Stream;
        _icon = new TaskbarIcon
        {
            ToolTipText = "ScreenSound",
            Icon = new System.Drawing.Icon(stream),
            ContextMenu = _menu,
            MenuActivation = PopupActivationMode.RightClick,
            NoLeftClickDelay = true,
        };
        _icon.TrayLeftMouseUp += (_, _) => OpenPanel();
        _icon.TrayMouseDoubleClick += (_, _) => OpenPanel();
        _icon.ForceCreate();
    }

    public void OpenPanel(bool nearCursor = true)
    {
        // clicar no ícone com o painel aberto o desativa (e esconde) antes do clique chegar: isso é "fechar"
        if (nearCursor && (DateTime.UtcNow - _panel.LastHiddenAt) < TimeSpan.FromMilliseconds(300)) return;
        NativeMethods.POINT? anchor = null;
        if (nearCursor && NativeMethods.GetCursorPos(out var p)) anchor = p;
        _panel.ShowNear(anchor);
    }

    public void Notify(Notice notice) =>
        _icon.ShowNotification(notice.Title, notice.Text, notice.IsError ? NotificationIcon.Error : NotificationIcon.Info);

    private void RebuildMenu(Action openSettings, Action exit)
    {
        MenuItem Item(string header, Action click, string? gesture = null, bool check = false)
        {
            var item = new MenuItem
            {
                Header = header, InputGestureText = gesture ?? "",
                Style = (Style)Application.Current.FindResource("ScreenMenuItem"),
            };
            if (check)
                item.Icon = new Glyph
                {
                    Width = 18, Height = 18, StrokeWidth = 2.2, Data = (System.Windows.Media.Geometry)Application.Current.FindResource("Icon.check"),
                };
            if (item.Icon is Glyph g) g.SetResourceReference(Glyph.StrokeProperty, "AccentBrush");
            item.Click += (_, _) => click();
            return item;
        }

        _menu.Items.Clear();
        foreach (var m in _vm.Modes)
        {
            var id = m.Id;
            _menu.Items.Add(Item(m.Name, async () => await _vm.ApplyModeAsync(id), check: m.IsActive));
        }
        _menu.Items.Add(new Separator { Style = (Style)Application.Current.FindResource("ScreenMenuSeparator") });
        _menu.Items.Add(Item("Abrir painel", () => OpenPanel(), "Duplo clique"));
        _menu.Items.Add(Item("Configurações", openSettings));
        _menu.Items.Add(Item("Sair", exit));
    }

    public void Dispose() => _icon.Dispose();
}
