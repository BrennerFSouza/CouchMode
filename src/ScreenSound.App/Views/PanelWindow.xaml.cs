using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using ScreenSound.App.Services;
using ScreenSound.App.ViewModels;

namespace ScreenSound.App.Views;

public partial class PanelWindow : Window
{
    private readonly PanelViewModel _vm;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };

    public event Action? SettingsRequested;
    public DateTime LastHiddenAt { get; private set; } = DateTime.MinValue;

    public PanelWindow(PanelViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        DataContext = vm;
        _timer.Tick += async (_, _) => { if (!_vm.IsBusy) await _vm.RefreshAsync(); };
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) _timer.Start(); else { _timer.Stop(); LastHiddenAt = DateTime.UtcNow; }
        };
    }

    /// <summary>Abre o painel junto do ponto dado (px de tela); sem ponto, no canto padrão do monitor principal.</summary>
    public void ShowNear(NativeMethods.POINT? anchor)
    {
        Opacity = 0;
        if (!IsVisible) Show();
        UpdateLayout();

        var a = anchor ?? PrimaryCorner();
        var (monitor, work, dpi) = NativeMethods.MonitorAt(a);
        var w = ActualWidth * dpi; var h = ActualHeight * dpi;
        var icon = new Box(a.X - 12, a.Y - 12, 24, 24);
        // a janela tem 16 de margem transparente (sombra): o espaço visível até a barra é ~12 px
        var (x, y) = TrayPlacement.Position(icon, monitor, work, w, h, 12 - 16 * dpi);
        NativeMethods.SetWindowPos(new WindowInteropHelper(this).Handle, IntPtr.Zero, (int)x, (int)y, 0, 0,
            NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);
        Opacity = 1;
        Activate();
        _ = _vm.RefreshAsync();
    }

    private static NativeMethods.POINT PrimaryCorner()
    {
        var h = NativeMethods.MonitorFromPoint(default, NativeMethods.MONITOR_DEFAULTTOPRIMARY);
        var info = new NativeMethods.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        NativeMethods.GetMonitorInfo(h, ref info);
        return new NativeMethods.POINT { X = info.rcWork.Right - 1, Y = info.rcWork.Bottom - 1 };
    }

    private void OnDeactivated(object? sender, EventArgs e) { if (IsVisible) Hide(); }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Hide(); e.Handled = true; }
    }

    private static T? Item<T>(object sender) where T : class => (sender as FrameworkElement)?.DataContext as T;

    private async void OnModeClick(object sender, RoutedEventArgs e)
    {
        if (Item<ModeCard>(sender) is { } m) await _vm.ApplyModeAsync(m.Id);
    }

    private async void OnDisplayToggle(object sender, RoutedEventArgs e)
    {
        if (Item<DisplayItem>(sender) is { } d) await _vm.ToggleDisplayAsync(d.Id);
    }

    private async void OnOutputClick(object sender, RoutedEventArgs e)
    {
        if (Item<AudioItem>(sender) is { } o) await _vm.SetOutputAsync(o.Id);
    }

    private async void OnRetryClick(object sender, RoutedEventArgs e) => await _vm.RetryAsync();
    private void OnDismissClick(object sender, RoutedEventArgs e) => _vm.DismissError();
    private void OnSettingsClick(object sender, RoutedEventArgs e) { Hide(); SettingsRequested?.Invoke(); }
}
