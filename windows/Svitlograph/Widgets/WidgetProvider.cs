using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Windows.Widgets;
using Microsoft.Windows.Widgets.Providers;
using Svitlograph.Core;
using Svitlograph.Ui;

namespace Svitlograph.Widgets;

/// Windows 11 Widgets board provider: one widget per address, picked in Customize (default: the selected address).
[ComVisible(true)]
[Guid(Clsid)]
[ClassInterface(ClassInterfaceType.None)]
public sealed partial class WidgetProvider : IWidgetProvider, IWidgetProvider2
{
    public const string Clsid = "E11783BE-600D-4E30-91EF-9E7D279E40F5";
    public static readonly WidgetProvider Instance = new();

    sealed class Info
    {
        public required string Id;
        public string Size = "medium";
        public string? AddressId;
        public bool Customizing;
        public string? LastCard;
    }

    readonly object _gate = new();
    readonly Dictionary<string, Info> _widgets = [];
    /// Where tap actions go: the tray app opens its panel; a widget-only process launches the app.
    public static Action<string>? OpenApp;

    WidgetProvider()
    {
        try
        {
            foreach (var w in WidgetManager.GetDefault().GetWidgetInfos() ?? [])
            {
                var ctx = w.WidgetContext;
                _widgets[ctx.Id] = new Info { Id = ctx.Id, Size = SizeName(ctx.Size), AddressId = Nullable(w.CustomState) };
            }
        }
        catch (Exception e) { Log.Write("widgets: recover: " + e.Message); }
    }

    public int Count { get { lock (_gate) return _widgets.Count; } }

    static string? Nullable(string? s) => string.IsNullOrEmpty(s) ? null : s;

    static string SizeName(WidgetSize s) => s switch
    {
        WidgetSize.Small => "small",
        WidgetSize.Large => "large",
        _ => "medium",
    };

    public void CreateWidget(WidgetContext ctx)
    {
        lock (_gate)
        {
            _widgets[ctx.Id] = new Info { Id = ctx.Id, Size = SizeName(ctx.Size), AddressId = DataService.Instance.Selected?.Id };
            Log.Write($"widget created {ctx.Id} {ctx.Size}");
            Update(_widgets[ctx.Id], force: true);
        }
    }

    public void DeleteWidget(string widgetId, string customState)
    {
        lock (_gate) _widgets.Remove(widgetId);
        Log.Write($"widget deleted {widgetId}");
    }

    public void OnActionInvoked(WidgetActionInvokedArgs args)
    {
        lock (_gate)
        {
            var id = args.WidgetContext.Id;
            if (!_widgets.TryGetValue(id, out var w)) _widgets[id] = w = new Info { Id = id, Size = SizeName(args.WidgetContext.Size) };
            switch (args.Verb)
            {
                case "save":
                    try
                    {
                        using var doc = JsonDocument.Parse(string.IsNullOrEmpty(args.Data) ? "{}" : args.Data);
                        if (doc.RootElement.TryGetProperty("address", out var v)) w.AddressId = v.GetString();
                    }
                    catch (Exception e) { Log.Write("widget save: " + e.Message); }
                    w.Customizing = false;
                    break;
                case "cancel":
                    w.Customizing = false;
                    break;
                case "customize":
                    w.Customizing = true;
                    break;
                case "add":
                    OpenApp?.Invoke("add");
                    break;
                default:
                    OpenApp?.Invoke("panel:" + (w.AddressId ?? ""));
                    break;
            }
            Update(w, force: true);
        }
    }

    public void OnWidgetContextChanged(WidgetContextChangedArgs args)
    {
        lock (_gate)
        {
            var ctx = args.WidgetContext;
            if (!_widgets.TryGetValue(ctx.Id, out var w)) _widgets[ctx.Id] = w = new Info { Id = ctx.Id };
            w.Size = SizeName(ctx.Size);
            Update(w, force: true);
        }
    }

    public void Activate(WidgetContext ctx)
    {
        lock (_gate)
        {
            if (!_widgets.TryGetValue(ctx.Id, out var w)) _widgets[ctx.Id] = w = new Info { Id = ctx.Id, AddressId = DataService.Instance.Selected?.Id };
            w.Size = SizeName(ctx.Size);
            Update(w, force: true);
        }
    }

    public void Deactivate(string widgetId) { }

    public void OnCustomizationRequested(WidgetCustomizationRequestedArgs args)
    {
        lock (_gate)
        {
            var ctx = args.WidgetContext;
            if (!_widgets.TryGetValue(ctx.Id, out var w)) _widgets[ctx.Id] = w = new Info { Id = ctx.Id, Size = SizeName(ctx.Size) };
            w.Customizing = true;
            Update(w, force: true);
        }
    }

    /// Refresh every widget whose card text changed (data, minute countdown, theme, addresses).
    public void UpdateAll(bool force = false)
    {
        lock (_gate)
        {
            foreach (var w in _widgets.Values) Update(w, force);
        }
    }

    void Update(Info w, bool force)
    {
        try
        {
            var d = DataService.Instance;
            var p = WidgetPal();
            var now = DataService.Now;
            string card;
            if (w.Customizing)
                card = Cards.Customize(d.Settings.Addresses, w.AddressId ?? d.Selected?.Id, p, w.Size);
            else if (d.Settings.Addresses.Count == 0)
                card = Cards.Message("Немає адрес", "Додайте адресу в Світлографі, і віджет покаже її графік.", p, "add", w.Size);
            else
            {
                w.AddressId ??= d.Selected?.Id;
                var a = d.Settings.Addresses.FirstOrDefault(x => x.Id == w.AddressId);
                card = a is null
                    ? Cards.Message("Адресу видалено", "Торкніться, щоб вибрати іншу.", p, "customize", w.Size)
                    : Cards.Status(a, w.Size, p, now);
            }
            if (!force && card == w.LastCard) return;
            w.LastCard = card;
            WidgetManager.GetDefault().UpdateWidget(new WidgetUpdateRequestOptions(w.Id)
            {
                Template = card,
                Data = "{}",
                CustomState = w.AddressId ?? "",
            });
        }
        catch (Exception e) { Log.Write($"widget update {w.Id}: {e.Message}"); }
    }

    /// The app theme; "Як у Windows" follows the Windows app mode (the board follows it too).
    static Pal WidgetPal() => Themes.Current;
}

/// Registers the provider's class object so the Widgets board can reach it (in the tray app or a widget-only process).
public static class ComServer
{
    [ComImport, Guid("00000001-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IClassFactory
    {
        [PreserveSig] int CreateInstance(IntPtr outer, ref Guid riid, out IntPtr obj);
        [PreserveSig] int LockServer(bool fLock);
    }

    [ComVisible(true)]
    sealed class Factory : IClassFactory
    {
        public int CreateInstance(IntPtr outer, ref Guid riid, out IntPtr obj)
        {
            obj = IntPtr.Zero;
            if (outer != IntPtr.Zero) return unchecked((int)0x80040110); // CLASS_E_NOAGGREGATION
            var unk = WinRT.MarshalInspectable<IWidgetProvider>.FromManaged(WidgetProvider.Instance);
            try { return Marshal.QueryInterface(unk, in riid, out obj); }
            finally { Marshal.Release(unk); }
        }

        public int LockServer(bool fLock) => 0;
    }

    [DllImport("ole32.dll")]
    static extern int CoRegisterClassObject(ref Guid clsid, [MarshalAs(UnmanagedType.IUnknown)] object obj, uint ctx, uint flags, out uint cookie);
    [DllImport("ole32.dll")] static extern int CoRevokeClassObject(uint cookie);

    static uint _cookie;
    static readonly ManualResetEventSlim Stop = new();

    /// Registers from an MTA thread that stays alive, so calls never wait on the UI thread.
    public static void Register()
    {
        using var done = new ManualResetEventSlim();
        var t = new Thread(() =>
        {
            var clsid = Guid.Parse(WidgetProvider.Clsid);
            int hr = CoRegisterClassObject(ref clsid, new Factory(), 4 /* LOCAL_SERVER */, 1 /* MULTIPLEUSE */, out _cookie);
            Log.Write($"widget class registered: 0x{hr:X8}");
            done.Set();
            Stop.Wait();
            if (_cookie != 0) CoRevokeClassObject(_cookie);
        }) { IsBackground = true, Name = "WidgetComServer" };
        t.SetApartmentState(ApartmentState.MTA);
        t.Start();
        done.Wait(5000);
        _ = WidgetProvider.Instance; // recover placed widgets now
    }

    public static void Revoke() => Stop.Set();
}
