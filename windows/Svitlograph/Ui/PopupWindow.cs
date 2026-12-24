using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using WinRT.Interop;
using static Svitlograph.Ui.Native;

namespace Svitlograph.Ui;

/// A borderless always-on-top flyout window (the panel and the tray menu): acrylic, rounded,
/// sized to its content, closes on Esc or when it loses focus.
public abstract class PopupWindow : Window
{
    public readonly IntPtr Hwnd;
    protected readonly Grid Root = new();
    readonly Border _tint = new();
    protected readonly double LogicalWidth;
    public DateTime HiddenAt { get; private set; }
    DateTime _shownAt;
    public bool IsOpen { get; private set; }
    /// Keeps the window open while a child (e.g. a dialog it started) takes focus.
    protected bool HoldOpen;

    protected PopupWindow(string title, double width)
    {
        Title = title;
        LogicalWidth = width;
        Hwnd = WindowNative.GetWindowHandle(this);
        var presenter = OverlappedPresenter.Create();
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.IsAlwaysOnTop = true;
        presenter.SetBorderAndTitleBar(true, false);
        AppWindow.SetPresenter(presenter);
        AppWindow.IsShownInSwitchers = false;
        AppWindow.Title = title;
        AppWindow.SetIcon("Assets\\app.ico");

        int pref = DWMWCP_ROUND;
        DwmSetWindowAttribute(Hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
        var ex = (long)GetWindowLongPtr(Hwnd, GWL_EXSTYLE);
        SetWindowLongPtr(Hwnd, GWL_EXSTYLE, (IntPtr)((ex | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW));

        SystemBackdrop = new DesktopAcrylicBackdrop();
        Root.Children.Add(_focusSink);
        _tint.Child = Root;
        Content = _tint;
        _tint.KeyDown += (_, e) =>
        {
            if (e.Key == Windows.System.VirtualKey.Escape) { e.Handled = true; OnEscape(); }
        };
        Activated += (_, e) =>
        {
            if (e.WindowActivationState != WindowActivationState.Deactivated || !IsOpen || HoldOpen) return;
            // Opened from the tray overflow: the overflow closing takes focus for a moment. Take it back.
            if ((DateTime.UtcNow - _shownAt).TotalMilliseconds < 700)
            {
                DispatcherQueue.TryEnqueue(() => { SetForegroundWindow(Hwnd); Activate(); });
                return;
            }
            Hide();
        };
        AppWindow.Closing += (_, e) => { e.Cancel = true; Hide(); };

        // Realise the XAML tree once, off screen, so the first open can measure its content.
        AppWindow.MoveAndResize(new RectInt32(-32000, -32000, 10, 10));
        Activate();
        AppWindow.Hide();
    }

    protected virtual void OnEscape() => Hide();

    // Holds focus (with no focus rectangle) while content is replaced. Removing the element that is
    // drawing a keyboard focus rectangle makes WinUI fail ("Invalid attribute value Unknown for property
    // Stroke") and stop drawing the whole process.
    readonly ContentControl _focusSink = new()
    {
        IsTabStop = true, UseSystemFocusVisuals = false, Width = 0, Height = 0, Opacity = 0,
        IsHitTestVisible = false,
    };

    protected void ParkFocus()
    {
        if (Content?.XamlRoot is { } xr && FocusManager.GetFocusedElement(xr) is DependencyObject f && f != _focusSink)
            _focusSink.Focus(FocusState.Programmatic);
    }

    protected void ApplyTheme(Pal p)
    {
        // The acrylic shows through a tint of the theme's surface (screens.html: --acr).
        _tint.Background = U.B(p.Surface, (byte)(p.Dark ? 0xEB : 0xE6));
        _tint.BorderBrush = U.B(p.Dark ? 0xFFFFFFu : 0x3A2A20u, (byte)(p.Dark ? 0x14 : 0x18));
        _tint.BorderThickness = new Thickness(0);
        _tint.RequestedTheme = p.Dark ? ElementTheme.Dark : ElementTheme.Light;
        AppWindow.TitleBar.PreferredTheme = p.Dark ? TitleBarTheme.Dark : TitleBarTheme.Light;
    }

    /// Logical content height for the current width.
    protected double MeasureHeight()
    {
        Root.Measure(new Windows.Foundation.Size(LogicalWidth, double.PositiveInfinity));
        return Math.Ceiling(Root.DesiredSize.Height);
    }

    /// Opens above the tray (respecting the taskbar's edge and the work area) or at a point.
    public void ShowNear(POINT anchor, bool atPoint)
    {
        uint dpi = DpiAt(anchor);
        double s = dpi / 96.0;
        var (mon, work) = MonitorAt(anchor);
        int w = (int)Math.Round(LogicalWidth * s);
        int h = (int)Math.Round(MeasureHeight() * s);
        int m = (int)Math.Round(12 * s);
        int x, y;
        if (atPoint)
        {
            x = anchor.X - w; y = anchor.Y - h;
            if (x < work.Left + m) x = anchor.X;
            if (y < work.Top + m) y = anchor.Y;
        }
        else if (work.Top > mon.Top) { x = work.Right - m - w; y = work.Top + m; }          // taskbar at the top
        else if (work.Left > mon.Left) { x = work.Left + m; y = work.Bottom - m - h; }      // left
        else if (work.Right < mon.Right) { x = work.Right - m - w; y = work.Bottom - m - h; } // right
        else { x = work.Right - m - w; y = work.Bottom - m - h; }                           // bottom
        x = Math.Clamp(x, work.Left, Math.Max(work.Left, work.Right - w));
        y = Math.Clamp(y, work.Top, Math.Max(work.Top, work.Bottom - h));
        if (h > work.Bottom - work.Top - 2 * m) { y = work.Top + m; h = work.Bottom - work.Top - 2 * m; }
        PlaceClient(x, y, w, h);
        _shownAt = DateTime.UtcNow;
        AppWindow.Show(true);
        SetForegroundWindow(Hwnd);
        Activate();
        IsOpen = true;
        Focus();
        // Templates are applied only once the window is live: fit the height again after that layout pass.
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, Refit);
    }

    /// Re-fit the height after the content changed while open (keeps the bottom edge in place).
    protected void Refit()
    {
        if (!IsOpen) return;
        var f = Frame(Hwnd);
        var pos = AppWindow.Position;
        var size = AppWindow.Size;
        int cx = pos.X + f.L, cy = pos.Y + f.T, cw = size.Width - f.L - f.R, ch = size.Height - f.T - f.B;
        double s = GetDpiForWindow(Hwnd) / 96.0;
        int h = (int)Math.Round(MeasureHeight() * s);
        if (h == ch) return;
        var (mon, work) = MonitorAt(new POINT { X = cx, Y = cy });
        int y = work.Top > mon.Top ? cy : cy + ch - h;
        y = Math.Clamp(y, work.Top, Math.Max(work.Top, work.Bottom - h));
        PlaceClient(cx, y, cw, h);
    }

    /// Positions the window so its visible client area is exactly this rectangle (the resize frame is invisible).
    void PlaceClient(int x, int y, int w, int h)
    {
        AppWindow.MoveAndResize(new RectInt32(x, y, w, h));
        var f = Frame(Hwnd);
        if (f.L != 0 || f.T != 0 || f.R != 0 || f.B != 0)
            AppWindow.MoveAndResize(new RectInt32(x - f.L, y - f.T, w + f.L + f.R, h + f.T + f.B));
    }

    protected virtual void Focus() { }

    public virtual void Hide()
    {
        if (!IsOpen) return;
        IsOpen = false;
        HiddenAt = DateTime.UtcNow;
        AppWindow.Hide();
    }
}
