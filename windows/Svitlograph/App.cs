using System.Diagnostics;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.XamlTypeInfo;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.AppNotifications;
using Svitlograph.Core;
using Svitlograph.Ui;
using Svitlograph.Widgets;
using Windows.ApplicationModel.Activation;

namespace Svitlograph;

public static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        try
        {
            if (args.Any(a => a.Equals("-RegisterProcessAsComServer", StringComparison.OrdinalIgnoreCase)))
                return WidgetOnly.Run();

            var activated = AppInstance.GetCurrent().GetActivatedEventArgs();
            var main = AppInstance.FindOrRegisterForKey("main");
            if (!main.IsCurrent)
            {
                // Single instance: a second launch (or a notification click) goes to the running app.
                Task.Run(() => main.RedirectActivationToAsync(activated).AsTask()).Wait(5000);
                return 0;
            }

            AppNotificationManager.Default.NotificationInvoked += (_, e) => App.Post(() => App.Handle(e.Argument));
            AppNotificationManager.Default.Register();

            Application.Start(p =>
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
                _ = new App(activated);
            });
            AppNotificationManager.Default.Unregister();
        }
        catch (Exception e)
        {
            Log.Write("fatal: " + e);
            return 1;
        }
        return 0;
    }
}

/// The Widgets board started the exe only for the widget provider: no tray, no windows.
static class WidgetOnly
{
    public static int Run()
    {
        Log.Write("widget-only process started");
        var d = DataService.Instance;
        WidgetProvider.OpenApp = cmd => LaunchApp(cmd);
        ComServer.Register();
        int empty = 0;
        var lastRefresh = DateTimeOffset.MinValue;
        while (true)
        {
            try
            {
                d.ReloadIfChanged();
                var now = DataService.Now;
                if (now - d.Cache.FetchedAt > TimeSpan.FromMinutes(15) && now - lastRefresh > TimeSpan.FromMinutes(5))
                {
                    lastRefresh = now;
                    d.RefreshAsync().Wait(60_000);
                }
                WidgetProvider.Instance.UpdateAll();
                empty = WidgetProvider.Instance.Count == 0 ? empty + 1 : 0;
                if (empty >= 3) break;
            }
            catch (Exception e) { Log.Write("widget-only: " + e.Message); }
            var n = DateTime.Now;
            Thread.Sleep(TimeSpan.FromSeconds(60 - n.Second) - TimeSpan.FromMilliseconds(n.Millisecond) + TimeSpan.FromMilliseconds(200));
        }
        ComServer.Revoke();
        Log.Write("widget-only process exits");
        return 0;
    }

    public static void LaunchApp(string cmd)
    {
        try { Process.Start(new ProcessStartInfo("svitlograph.exe", "--cmd " + cmd) { UseShellExecute = true }); }
        catch (Exception e) { Log.Write("launch app: " + e.Message); }
    }
}

public sealed class App : Application, IXamlMetadataProvider
{
    public const string StartupTaskId = "SvitlographStartup";
    public const string UpdatesUrl = "https://svitlograph.zgv2.dev";
    public static string VersionText
    {
        get
        {
            try { var v = Windows.ApplicationModel.Package.Current.Id.Version; return $"{v.Major}.{v.Minor}.{v.Build}"; }
            catch { return "1.0.0"; }
        }
    }

    readonly XamlControlsXamlMetaDataProvider _meta = new();
    static App? _app;
    readonly AppActivationArguments _launch;
    DispatcherQueue _dq = null!;
    Tray _tray = null!;
    PanelWindow _panel = null!;
    MenuWindow _menu = null!;
    SettingsWindow? _settings;
    DispatcherQueueTimer _minute = null!, _refresh = null!, _debounce = null!;
    static DataService D => DataService.Instance;

    public App(AppActivationArguments launch)
    {
        _app = this;
        _launch = launch;
    }

    public IXamlType GetXamlType(Type type) => _meta.GetXamlType(type);
    public IXamlType GetXamlType(string fullName) => _meta.GetXamlType(fullName);
    public XmlnsDefinition[] GetXmlnsDefinitions() => _meta.GetXmlnsDefinitions();

    public static void Post(Action a) => _app?._dq.TryEnqueue(() =>
    {
        try { a(); } catch (Exception e) { Log.Write("ui: " + e); }
    });

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        Resources.MergedDictionaries.Add(new XamlControlsResources());
        _dq = DispatcherQueue.GetForCurrentThread();
        UnhandledException += (_, e) => { Log.Write("unhandled: " + e.Exception); e.Handled = true; };
        Log.Write($"app started {VersionText}{(DebugBuild ? " (debug)" : "")}");

        _panel = new PanelWindow();
        _menu = new MenuWindow();
        _tray = new Tray();
        _tray.LeftClick += pt => { Log.Write("tray: left click"); _menu.Hide(); _panel.Toggle(pt); };
        _tray.RightClick += pt => { Log.Write("tray: right click"); _panel.Hide(); _menu.OpenAt(pt); };
        _tray.Environment += () => Post(() => { UpdateTray(force: true); if (D.Settings.Theme == "system") OnDataChanged(); });
        _tray.Resumed += () => Post(() => _ = D.RefreshAsync());
        _tray.Show();

        Host.Init(OpenPanel, OpenSettings, AddAddress, Quit);
        D.Changed += () => Post(OnDataChanged);
        WidgetProvider.OpenApp = cmd => Post(() => Handle(cmd.StartsWith("panel") ? "action=open&address=" + cmd[(cmd.IndexOf(':') + 1)..] : "--cmd " + cmd));
        ComServer.Register();

        try
        {
            Windows.Networking.Connectivity.NetworkInformation.NetworkStatusChanged += _ => Post(() =>
            {
                _debounce.Stop();
                _debounce.Start();
            });
        }
        catch (Exception e) { Log.Write("network events: " + e.Message); }

        _debounce = _dq.CreateTimer();
        _debounce.Interval = TimeSpan.FromSeconds(5);
        _debounce.IsRepeating = false;
        _debounce.Tick += (_, _) => _ = D.RefreshAsync();

        _refresh = _dq.CreateTimer();
        _refresh.Interval = TimeSpan.FromMinutes(15);
        _refresh.Tick += (_, _) => _ = D.RefreshAsync();
        _refresh.Start();

        _minute = _dq.CreateTimer();
        _minute.IsRepeating = false;
        _minute.Tick += (_, _) => { MinuteTick(); ScheduleMinute(); };
        ScheduleMinute();

        AppInstance.GetCurrent().Activated += (_, e) => Post(() => Activated(e));

        UpdateTray(force: true);
        Notifier.Reschedule();
        _ = D.RefreshAsync();
        Activated(_launch, first: true);
    }

    static bool DebugBuild =>
#if DEBUG
        true;
#else
        false;
#endif

    void ScheduleMinute()
    {
        var n = DateTime.Now;
        _minute.Interval = TimeSpan.FromSeconds(60 - n.Second) - TimeSpan.FromMilliseconds(n.Millisecond) + TimeSpan.FromMilliseconds(150);
        _minute.Start();
    }

    string _lastDay = "";

    void MinuteTick()
    {
        D.ReloadIfChanged();
        UpdateTray();
        if (_panel.IsOpen) _panel.Rebuild();
        WidgetProvider.Instance.UpdateAll();
        // A new Kyiv day: today's schedule may already be published.
        var day = Kyiv.DayKey(DataService.Now);
        if (_lastDay != "" && day != _lastDay) _ = D.RefreshAsync();
        _lastDay = day;
    }

    void OnDataChanged()
    {
        UpdateTray(force: true);
        if (_panel.IsOpen) _panel.Rebuild();
        if (_settings?.IsVisible == true) _settings.Rebuild();
        WidgetProvider.Instance.UpdateAll();
        Notifier.Reschedule();
    }

    void UpdateTray(bool force = false)
    {
        var a = D.Selected;
        var now = DataService.Now;
        if (a is null) { _tray.Update(TrayState.Empty, "Світлограф\nДодайте адресу", force); return; }
        var s = D.ScheduleFor(a);
        var st = s?.Status(now) ?? NowStatus.None;
        string tip;
        if (st.Power is null) tip = $"{a.Title} · Немає графіка";
        else if (st.Power == Power.Off) tip = $"{a.Title} · {st.Label}\n{st.TooltipTail(now)}";
        else
        {
            var until = st.Until(now);
            tip = $"{a.Title} · {st.Label}" + (st.ChangesAt != null ? $" {until}\n{st.Countdown(now)}" : $"\n{until}");
        }
        if (D.Offline && D.HasData) tip += $"\nОфлайн · дані за {Texts.DataTime(D.Cache.FetchedAt, now)}";
        var state = D.Offline || !D.HasData ? TrayState.Offline : st.Power switch
        {
            Power.On => TrayState.On,
            Power.Off => TrayState.Off,
            Power.Maybe => TrayState.Maybe,
            _ => TrayState.Empty,
        };
        _tray.Update(state, tip, force);
    }

    void Activated(AppActivationArguments e, bool first = false)
    {
        switch (e.Kind)
        {
            case ExtendedActivationKind.StartupTask:
                if (!first) OpenPanel(); // started at sign-in: stay in the tray
                break;
            case ExtendedActivationKind.AppNotification:
                if (e.Data is AppNotificationActivatedEventArgs n) Handle(n.Argument);
                else OpenPanel();
                break;
            case ExtendedActivationKind.Launch:
                var args = (e.Data as ILaunchActivatedEventArgs)?.Arguments ?? "";
                if (args.Contains("--cmd")) Handle(args);
                else OpenPanel();
                break;
            default:
                if (!first) OpenPanel();
                break;
        }
    }

    /// Notification arguments ("action=open&address=…") and command-line commands ("--cmd panel").
    public static void Handle(string arg)
    {
        var app = _app;
        if (app is null) return;
        Log.Write("command: " + arg);
        if (arg.Contains("action=open"))
        {
            var id = arg.Split('&').FirstOrDefault(x => x.StartsWith("address="))?["address=".Length..];
            if (!string.IsNullOrEmpty(id) && D.Settings.Addresses.Any(a => a.Id == id) && D.Selected?.Id != id) D.Select(id);
            app.OpenPanel();
            return;
        }
        if (arg == "dismiss") return;
        var cmd = arg.Split("--cmd", 2).Last().Trim();
        switch (cmd)
        {
            case "panel": app.OpenPanel(); break;
            case "menu": Native.GetCursorPos(out var pt); app._menu.OpenAt(pt); break;
            case "settings": app.OpenSettings(); break;
            case "add": app.AddAddress(); break;
            case "refresh": _ = D.RefreshAsync(); break;
            case "hide": app._panel.Hide(); app._menu.Hide(); app._settings?.HideWindow(); break;
            case "debug-reload": D.ReloadDebug(); _ = D.RefreshAsync(); break;
            case "quit": app.Quit(); break;
            default:
                if (cmd.StartsWith("theme:")) { D.Settings.Theme = cmd[6..]; D.SaveSettings(); }
                else if (cmd.StartsWith("select:")) { var i = int.Parse(cmd[7..]); if (i < D.Settings.Addresses.Count) D.Select(D.Settings.Addresses[i].Id); }
                else app.OpenPanel();
                break;
        }
    }

    void OpenPanel()
    {
        _menu.Hide();
        if (_tray.IconRect() is { } r)
            _panel.Toggle(new Native.POINT { X = (r.Left + r.Right) / 2, Y = (r.Top + r.Bottom) / 2 }, forceOpen: true);
        else _panel.Open();
    }

    void OpenSettings()
    {
        _settings ??= new SettingsWindow();
        _settings.ShowWindow();
    }

    async void AddAddress()
    {
        OpenSettings();
        await Task.Delay(250);
        if (_settings != null) await _settings.AddAddress();
    }

    void Quit()
    {
        try
        {
            ComServer.Revoke();
            _tray.Dispose();
            _settings?.Close();
        }
        catch { }
        Exit();
        Environment.Exit(0);
    }
}

/// What the windows call back into.
public static class Host
{
    static Action _panel = () => { }, _settings = () => { }, _add = () => { }, _quit = () => { };

    public static void Init(Action panel, Action settings, Action add, Action quit)
    {
        _panel = panel; _settings = settings; _add = add; _quit = quit;
    }

    public static void OpenPanel() => _panel();
    public static void OpenSettings() => _settings();
    public static void AddAddress() => _add();
    public static void Quit() => _quit();
}
