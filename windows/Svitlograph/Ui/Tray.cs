using System.Runtime.InteropServices;
using static Svitlograph.Ui.Native;

namespace Svitlograph.Ui;

/// The notification-area icon: a hidden Win32 window receives its clicks on the UI thread.
public sealed class Tray : IDisposable
{
    const int CallbackMsg = WM_APP + 1;
    const int IconId = 1;

    readonly WndProc _proc; // kept alive for the window class
    readonly IntPtr _hwnd;
    readonly uint _taskbarCreated;
    IntPtr _icon;
    string _tip = "Світлограф";
    TrayState _state = TrayState.Empty;
    bool _added;

    public event Action<POINT>? LeftClick;
    public event Action<POINT>? RightClick;
    /// Taskbar colour, DPI or display changed: redraw the glyph.
    public event Action? Environment;
    public event Action? Resumed;

    public Tray()
    {
        _proc = Proc;
        var wc = new WNDCLASSEXW
        {
            cbSize = Marshal.SizeOf<WNDCLASSEXW>(),
            lpfnWndProc = _proc,
            hInstance = GetModuleHandleW(null),
            lpszClassName = "SvitlographTray",
        };
        RegisterClassExW(ref wc);
        _hwnd = CreateWindowExW(0, "SvitlographTray", "Світлограф", 0, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, wc.hInstance, IntPtr.Zero);
        _taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
    }

    public IntPtr Handle => _hwnd;

    NOTIFYICONDATAW Data(int flags) => new()
    {
        cbSize = Marshal.SizeOf<NOTIFYICONDATAW>(),
        hWnd = _hwnd,
        uID = IconId,
        uFlags = flags,
        uCallbackMessage = CallbackMsg,
        hIcon = _icon,
        szTip = _tip.Length > 127 ? _tip[..127] : _tip,
        szInfo = "",
        szInfoTitle = "",
    };

    public void Show()
    {
        Render();
        var d = Data(NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP);
        _added = Shell_NotifyIconW(NIM_ADD, ref d);
        d.uVersion = NOTIFYICON_VERSION_4;
        Shell_NotifyIconW(NIM_SETVERSION, ref d);
    }

    public void Update(TrayState state, string tip, bool force = false)
    {
        if (!force && state == _state && tip == _tip) return;
        bool redraw = force || state != _state;
        _state = state;
        _tip = tip;
        if (redraw) Render();
        var d = Data(NIF_ICON | NIF_TIP | NIF_SHOWTIP);
        if (!Shell_NotifyIconW(NIM_MODIFY, ref d) && !_added) Show();
    }

    public int IconPixels()
    {
        GetCursorPos(out var p);
        var r = IconRect();
        var at = r is { } rr ? new POINT { X = (rr.Left + rr.Right) / 2, Y = (rr.Top + rr.Bottom) / 2 } : p;
        return GetSystemMetricsForDpi(SM_CXSMICON, DpiAt(at));
    }

    void Render()
    {
        var old = _icon;
        _icon = Glyphs.TrayIcon(_state, IconPixels(), Themes.TaskbarDark());
        if (old != IntPtr.Zero) DestroyIcon(old);
    }

    public RECT? IconRect()
    {
        var id = new NOTIFYICONIDENTIFIER { cbSize = Marshal.SizeOf<NOTIFYICONIDENTIFIER>(), hWnd = _hwnd, uID = IconId };
        return Shell_NotifyIconGetRect(ref id, out var r) == 0 ? r : null;
    }

    IntPtr Proc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (msg == CallbackMsg)
            {
                int ev = (int)((long)lParam & 0xFFFF);
                var pt = new POINT { X = (short)((long)wParam & 0xFFFF), Y = (short)(((long)wParam >> 16) & 0xFFFF) };
                switch (ev)
                {
                    case NIN_SELECT:
                    case NIN_KEYSELECT:
                        LeftClick?.Invoke(pt);
                        break;
                    case WM_CONTEXTMENU:
                        RightClick?.Invoke(pt);
                        break;
                }
                return IntPtr.Zero;
            }
            if (msg == _taskbarCreated)
            {
                _added = false;
                Show();
                return IntPtr.Zero;
            }
            if (msg is WM_SETTINGCHANGE or (uint)WM_DPICHANGED or WM_DISPLAYCHANGE)
            {
                Environment?.Invoke();
            }
            if (msg == WM_POWERBROADCAST && (long)wParam == 0x12 /* PBT_APMRESUMEAUTOMATIC */)
            {
                Resumed?.Invoke();
            }
        }
        catch (Exception e) { Core.Log.Write("tray: " + e); }
        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    public void Dispose()
    {
        var d = Data(0);
        Shell_NotifyIconW(NIM_DELETE, ref d);
        if (_icon != IntPtr.Zero) DestroyIcon(_icon);
        DestroyWindow(_hwnd);
    }
}
