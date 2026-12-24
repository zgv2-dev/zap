using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Svitlograph.Core;
using Windows.ApplicationModel;
using WinRT.Interop;

namespace Svitlograph.Ui;

/// Налаштування (panel 8): a normal Mica window. Closing it leaves the app in the tray.
public sealed class SettingsWindow : Window
{
    static DataService D => DataService.Instance;
    public readonly IntPtr Hwnd;
    readonly Grid _root = new();
    readonly Grid _titleBar = new() { Height = 40 };
    readonly ScrollViewer _scroll = new();
    readonly StackPanel _main = new() { Padding = new Thickness(32, 24, 32, 32), Spacing = 4, MaxWidth = 900 };
    (SavedAddress Address, int Index, bool WasSelected)? _deleted;
    DispatcherTimer? _undoTimer;
    bool _dialogOpen;
    public bool IsVisible { get; private set; }
    StartupTaskState? _startup;

    public SettingsWindow()
    {
        Title = "Світлограф · Налаштування";
        Hwnd = WindowNative.GetWindowHandle(this);
        ExtendsContentIntoTitleBar = true;
        SystemBackdrop = new MicaBackdrop();
        AppWindow.SetIcon("Assets\\app.ico");
        AppWindow.Title = Title;
        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _root.Children.Add(_titleBar);
        _root.Children.Add(_focusSink);
        Grid.SetRow(_scroll, 1);
        _scroll.Content = _main;
        _root.Children.Add(_scroll);
        Content = _root;
        SetTitleBar(_titleBar);
        AppWindow.Closing += (_, e) => { e.Cancel = true; HideWindow(); };
        _root.KeyDown += (_, e) =>
        {
            if (e.Key == Windows.System.VirtualKey.Escape && !_dialogOpen) { e.Handled = true; HideWindow(); }
        };
        double s = Native.GetDpiForWindow(Hwnd) / 96.0;
        AppWindow.Resize(new Windows.Graphics.SizeInt32((int)(840 * s), (int)(900 * s)));
        CenterOnScreen();
    }

    void CenterOnScreen()
    {
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        var size = AppWindow.Size;
        int h = Math.Min(size.Height, area.Height - 40);
        AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(area.X + (area.Width - size.Width) / 2, area.Y + (area.Height - h) / 2, size.Width, h));
    }

    public async void ShowWindow()
    {
        await LoadStartup();
        RebuildNow();
        AppWindow.Show(true);
        Activate();
        Native.SetForegroundWindow(Hwnd);
        IsVisible = true;
    }

    public void HideWindow()
    {
        IsVisible = false;
        AppWindow.Hide();
    }

    async Task LoadStartup()
    {
        try { _startup = (await StartupTask.GetAsync(App.StartupTaskId)).State; }
        catch { _startup = null; }
    }

    bool _rebuildQueued;

    /// Coalesced, like the panel: never two rebuilds in one frame.
    public void Rebuild()
    {
        if (_rebuildQueued) return;
        _rebuildQueued = true;
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            _rebuildQueued = false;
            RebuildNow();
        });
    }

    // See PopupWindow: never remove the element that draws a keyboard focus rectangle.
    readonly ContentControl _focusSink = new()
    {
        IsTabStop = true, UseSystemFocusVisuals = false, Width = 0, Height = 0, Opacity = 0, IsHitTestVisible = false,
    };

    void RebuildNow()
    {
        string? focusName = null;
        var focusState = FocusState.Programmatic;
        if (Content?.XamlRoot is { } xr && FocusManager.GetFocusedElement(xr) is Control fc && fc != _focusSink)
        {
            focusName = AutomationProperties.GetName(fc);
            focusState = fc.FocusState;
            _focusSink.Focus(FocusState.Programmatic);
        }
        RebuildContent();
        if (!string.IsNullOrEmpty(focusName))
            DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
            {
                if (FindByName(_main, focusName) is Control c) c.Focus(focusState == FocusState.Unfocused ? FocusState.Programmatic : focusState);
            });
    }

    static DependencyObject? FindByName(DependencyObject root, string name)
    {
        int n = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < n; i++)
        {
            var c = VisualTreeHelper.GetChild(root, i);
            if (c is Control ctl && AutomationProperties.GetName(ctl) == name) return c;
            if (FindByName(c, name) is { } hit) return hit;
        }
        return null;
    }

    void RebuildContent()
    {
        var p = Themes.Current;
        _root.RequestedTheme = p.Dark ? ElementTheme.Dark : ElementTheme.Light;
        _root.Background = U.B(p.Surface, 0xF2);
        var tb = AppWindow.TitleBar;
        tb.PreferredTheme = p.Dark ? TitleBarTheme.Dark : TitleBarTheme.Light;
        tb.ButtonBackgroundColor = Colors.Transparent;
        tb.ButtonInactiveBackgroundColor = Colors.Transparent;
        tb.ButtonForegroundColor = Pal.C(p.OnVariant);
        tb.ButtonHoverBackgroundColor = Pal.C(p.High);
        tb.ButtonHoverForegroundColor = Pal.C(p.On);

        _titleBar.Children.Clear();
        _titleBar.Background = U.B(Pal.Mix(p.Surface, p.HighHigh, 0.7));
        var title = U.Row(8, Icons.Make("boltf", 15, U.B(p.Yellow)), U.T("Світлограф · Налаштування", 12.5, p.On));
        title.Margin = new Thickness(14, 0, 0, 0);
        _titleBar.Children.Add(title);

        double offset = _scroll.VerticalOffset;
        _main.Children.Clear();
        var h2 = U.T("Налаштування", 26, p.On, U.Bold);
        h2.Margin = new Thickness(0, 0, 0, 14);
        _main.Children.Add(h2);

        H3("Адреси", p, first: true);
        var list = D.Settings.Addresses;
        var now = DataService.Now;
        if (list.Count == 0)
            _main.Children.Add(Card(U.T("Адрес ще немає. Додайте першу, і значок у треї покаже, чи є світло.", 13, p.OnVariant), p, 0, 1));
        for (int i = 0; i < list.Count; i++)
        {
            var a = list[i];
            bool sel = a.Id == D.Selected?.Id;
            bool off = D.ScheduleFor(a)?.Status(now).Power == Power.Off;
            var lead = new Border
            {
                Width = 34, Height = 34, CornerRadius = new CornerRadius(17),
                Background = U.B(off ? p.Ec : p.Pc),
                Child = Icons.Make(off ? "nobolt" : "bolt", 18, U.B(off ? p.OnEc : p.OnPc)),
            };
            var detail = a.Detail + (sel && list.Count > 1 ? " · у треї" : "");
            var text = U.Col(2, U.T(a.Title, 13.5, p.On, U.SemiBold), U.T(detail, 12, p.OnVariant));
            var edit = U.Btn(U.Row(6, Icons.Make("pen", 16, U.B(p.OnVariant)), U.T("Змінити", 13.5, p.OnVariant, U.SemiBold)), p, subtle: true, name: $"Змінити назву: {a.Title}");
            var id = a.Id;
            edit.Click += async (_, _) => await Rename(id);
            var del = U.Btn(Icons.Make("x", 16, U.B(p.OnVariant)), p, subtle: true, name: $"Видалити адресу {a.Title}");
            del.Click += (_, _) => Delete(id);
            var row = U.Cols("a,*,a,a", lead, text, edit, del);
            row.ColumnSpacing = 14;
            _main.Children.Add(Card(row, p, i, list.Count));
        }
        if (_deleted != null)
        {
            var undo = U.Btn(U.T("Скасувати", 13.5, p.On, U.SemiBold), p);
            undo.Click += (_, _) => { if (_deleted is { } d) { _deleted = null; D.Undo(d); } };
            var bar = U.Cols("a,*,a", Icons.Make("info", 18, U.B(p.OnVariant)), U.T("Адресу видалено", 13.5, p.On, U.SemiBold), undo);
            bar.ColumnSpacing = 12;
            var card = U.Card(bar, p.High, new Thickness(16, 10, 12, 10), 6);
            card.Margin = new Thickness(0, 6, 0, 0);
            AutomationProperties.SetLiveSetting(card, Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
            AutomationProperties.SetName(card, "Адресу видалено · Скасувати");
            _main.Children.Add(card);
        }
        var add = U.Btn(U.Row(6, Icons.Make("plus", 16, U.B(p.OnPrimary)), U.T("Додати адресу", 13.5, p.OnPrimary, U.SemiBold)), p, accent: true);
        add.HorizontalAlignment = HorizontalAlignment.Left;
        add.Margin = new Thickness(0, 10, 0, 0);
        add.Click += async (_, _) => await AddAddress();
        _main.Children.Add(add);

        H3("Сповіщення", p);
        var notify = U.Toggle(D.Settings.Notify, p, "Сповіщати про відключення");
        notify.Toggled += (_, _) => { if (D.Settings.Notify != notify.IsOn) { D.Settings.Notify = notify.IsOn; D.SaveSettings(); } };
        _main.Children.Add(Card(SettingRow("bell", "Сповіщати про відключення", "Для всіх збережених адрес", notify, p), p, 0, 2));
        var lead2 = new ComboBox { MinWidth = 120, FontSize = U.Fs(13.5) };
        AutomationProperties.SetName(lead2, "Наскільки раніше");
        int[] leads = [5, 10, 15, 30, 60];
        foreach (var m in leads) lead2.Items.Add(Texts.LeadText(m));
        lead2.SelectedIndex = Math.Max(0, Array.IndexOf(leads, D.Settings.LeadMinutes));
        lead2.SelectionChanged += (_, _) =>
        {
            var v = leads[Math.Max(0, lead2.SelectedIndex)];
            if (v != D.Settings.LeadMinutes) { D.Settings.LeadMinutes = v; D.SaveSettings(); }
        };
        StyleCombo(lead2, p);
        _main.Children.Add(Card(SettingRow(null, "Наскільки раніше", null, lead2, p), p, 1, 2));

        H3("Тема", p);
        var tiles = new WrapPanel { HorizontalSpacing = 10, VerticalSpacing = 10 };
        foreach (var t in Themes.All) tiles.Children.Add(ThemeTile(t, p));
        _main.Children.Add(tiles);

        H3("Запуск і оновлення", p);
        var startup = U.Toggle(_startup is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy, p, "Запускати разом із Windows");
        string startupSub = _startup switch
        {
            StartupTaskState.DisabledByUser => "Вимкнено в Параметрах Windows › Програми › Автозавантаження",
            StartupTaskState.DisabledByPolicy => "Вимкнено політикою організації",
            null => "Недоступно для цієї збірки",
            _ => "Значок з'являється в треї після входу",
        };
        startup.IsEnabled = _startup is StartupTaskState.Enabled or StartupTaskState.Disabled;
        startup.Toggled += async (_, _) => await SetStartup(startup.IsOn);
        _main.Children.Add(Card(SettingRow("pwr", "Запускати разом із Windows", startupSub, startup, p), p, 0, 2));
        var check = U.Btn(U.T("Перевірити", 13.5, p.On, U.SemiBold), p, name: "Перевірити оновлення");
        check.Click += async (_, _) => await Windows.System.Launcher.LaunchUriAsync(new Uri(App.UpdatesUrl));
        _main.Children.Add(Card(SettingRow("upd", $"Версія {App.VersionText}", "Оновлення завантажуються з svitlograph.zgv2.dev", check, p), p, 1, 2));

        _scroll.UpdateLayout();
        _scroll.ChangeView(null, offset, null, true);
    }

    void H3(string text, Pal p, bool first = false)
    {
        var t = U.T(text, 13.5, p.On, new Windows.UI.Text.FontWeight { Weight = 650 });
        t.Margin = new Thickness(2, first ? 0 : 18, 2, 8);
        _main.Children.Add(t);
    }

    static Border Card(UIElement child, Pal p, int index, int count)
    {
        double big = 6, small = 2;
        var r = count == 1 ? new CornerRadius(big)
            : index == 0 ? new CornerRadius(big, big, small, small)
            : index == count - 1 ? new CornerRadius(small, small, big, big)
            : new CornerRadius(small);
        return new Border
        {
            Background = U.B(p.Card),
            CornerRadius = r,
            Padding = new Thickness(16, 12, 16, 12),
            MinHeight = 62,
            Child = child,
            Margin = new Thickness(0, index == 0 ? 0 : -2, 0, 0),
        };
    }

    static FrameworkElement SettingRow(string? icon, string title, string? sub, FrameworkElement control, Pal p)
    {
        var text = sub == null ? (UIElement)U.T(title, 13.5, p.On, U.SemiBold)
            : U.Col(2, U.T(title, 13.5, p.On, U.SemiBold), U.T(sub, 12, p.OnVariant));
        var ic = icon == null ? new Border { Width = 20 } : Icons.Make(icon, 20, U.B(p.OnVariant));
        var g = U.Cols("a,*,a", ic, text, control);
        g.ColumnSpacing = 14;
        return g;
    }

    static void StyleCombo(ComboBox c, Pal p)
    {
        c.Background = U.B(p.High);
        c.Foreground = U.B(p.On);
        c.Resources["ComboBoxBackground"] = U.B(p.High);
        c.Resources["ComboBoxBackgroundPointerOver"] = U.B(p.HighHigh);
        c.Resources["ComboBoxBackgroundFocused"] = U.B(p.High);
        c.Resources["ComboBoxDropDownBackground"] = U.B(p.Surface);
        c.Resources["ComboBoxItemBackgroundSelected"] = U.B(p.High);
        c.Resources["ComboBoxItemPillFillBrush"] = U.B(p.Primary);
        c.CornerRadius = new CornerRadius(5);
    }

    FrameworkElement ThemeTile(ThemeChoice t, Pal current)
    {
        var tp = t.Pal;
        uint bg = tp.Card, fg = tp.On, bar = tp.Bar, ec = tp.Ec;
        if (t.Id == "system") { bg = 0xF3F3F3; fg = 0x1B1B1B; bar = 0xE9A35E; ec = 0xD9D9D9; }
        var mini = new Grid { Height = 6, ColumnSpacing = 2, Margin = new Thickness(0, 6, 0, 0) };
        foreach (var (w, c) in new[] { (5, bar), (2, ec), (4, bar) })
        {
            mini.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w, GridUnitType.Star) });
            var r = new Border { Background = U.B(c), CornerRadius = new CornerRadius(2) };
            Grid.SetColumn(r, mini.ColumnDefinitions.Count - 1);
            mini.Children.Add(r);
        }
        var preview = new Border
        {
            Background = U.B(bg), CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 7, 8, 7),
            Child = U.Col(0, U.T("Світло є", 11, fg, U.Black), mini),
        };
        var name = new TextBlock { FontSize = U.Fs(12), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 6, 4, 0), Foreground = U.B(current.On), FontWeight = U.SemiBold };
        name.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = t.Name });
        if (t.Sub.Length > 0) name.Inlines.Add(new Microsoft.UI.Xaml.Documents.LineBreak());
        if (t.Sub.Length > 0)
            name.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = t.Sub, Foreground = U.B(current.OnVariant), FontWeight = Microsoft.UI.Text.FontWeights.Medium });
        bool sel = D.Settings.Theme == t.Id;
        var b = new Button
        {
            Width = 117,
            Padding = new Thickness(6, 6, 6, 8),
            Background = U.B(current.Card),
            BorderBrush = sel ? U.B(current.Primary) : new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(6),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Top,
            Content = U.Col(0, preview, name),
        };
        b.Resources["ButtonBackgroundPointerOver"] = U.B(current.High);
        b.Resources["ButtonBackgroundPressed"] = U.B(current.HighHigh);
        b.Resources["ButtonBorderBrushPointerOver"] = sel ? U.B(current.Primary) : U.B(current.Outline);
        b.Resources["ButtonBorderBrushPressed"] = U.B(current.Primary);
        AutomationProperties.SetName(b, $"Тема {t.Name} {t.Sub}".Trim() + (sel ? ", вибрано" : ""));
        b.Click += (_, _) => { D.Settings.Theme = t.Id; D.SaveSettings(); };
        return b;
    }

    async Task SetStartup(bool on)
    {
        try
        {
            var task = await StartupTask.GetAsync(App.StartupTaskId);
            if (on) await task.RequestEnableAsync(); else task.Disable();
            _startup = task.State;
        }
        catch (Exception e) { Log.Write("startup: " + e.Message); }
        Rebuild();
    }

    void Delete(string id)
    {
        _deleted = D.Delete(id);
        _undoTimer?.Stop();
        _undoTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        _undoTimer.Tick += (_, _) => { _undoTimer?.Stop(); _deleted = null; Rebuild(); };
        _undoTimer.Start();
        Rebuild();
    }

    async Task Rename(string id)
    {
        var a = D.Settings.Addresses.FirstOrDefault(x => x.Id == id);
        if (a is null) return;
        var p = Themes.Current;
        var box = new TextBox { Text = a.Name, PlaceholderText = a.Place.Length > 0 ? a.Place : $"Черга {a.Queue}", FontSize = U.Fs(13.5) };
        AutomationProperties.SetName(box, "Назва");
        var chips = new WrapPanel { HorizontalSpacing = 6, VerticalSpacing = 6, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var n in D.FreeNames(id))
        {
            var c = Chip(n, p);
            c.Click += (_, _) => { box.Text = n; box.SelectionStart = n.Length; };
            chips.Children.Add(c);
        }
        var dlg = Dialog("Змінити назву", U.Col(0, Label("Назва", p), box, chips), "Зберегти", p);
        if (await ShowDialog(dlg) == ContentDialogResult.Primary) D.Rename(id, box.Text);
    }

    public async Task AddAddress()
    {
        if (_dialogOpen) return;
        var p = Themes.Current;
        var view = new AddAddressView(p);
        var dlg = Dialog("Нова адреса", view, "Додати", p);
        dlg.IsPrimaryButtonEnabled = false;
        view.CanAddChanged += ok => dlg.IsPrimaryButtonEnabled = ok;
        dlg.PrimaryButtonClick += (_, e) => { if (!view.CanAdd) e.Cancel = true; };
        view.Start();
        if (await ShowDialog(dlg) == ContentDialogResult.Primary && view.Result is { } r)
        {
            var added = D.Add(r.Name, r.Street, r.House, r.Queue);
            D.Select(added.Id);
        }
    }

    internal static TextBlock Label(string s, Pal p)
    {
        var t = U.T(s, 12.5, p.On);
        t.Margin = new Thickness(0, 10, 0, 5);
        return t;
    }

    internal static Button Chip(string text, Pal p, bool on = false)
    {
        var b = U.Btn(U.T(text, 12.5, on ? p.OnPrimary : p.On, U.SemiBold), p, accent: on);
        b.Padding = new Thickness(10, 3, 10, 4);
        b.MinHeight = 28;
        return b;
    }

    ContentDialog Dialog(string title, UIElement content, string primary, Pal p)
    {
        var dlg = new ContentDialog
        {
            Title = U.T(title, 19, p.On, new Windows.UI.Text.FontWeight { Weight = 650 }),
            Content = content,
            PrimaryButtonText = primary,
            CloseButtonText = "Скасувати",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = _root.XamlRoot,
            RequestedTheme = p.Dark ? ElementTheme.Dark : ElementTheme.Light,
        };
        var r = dlg.Resources;
        r["ContentDialogTopOverlay"] = U.B(p.Surface);
        r["ContentDialogBackground"] = U.B(p.Card);
        r["ContentDialogForeground"] = U.B(p.On);
        r["ContentDialogBorderBrush"] = U.B(p.Dark ? 0xFFFFFFu : 0x3A2A20u, 0x18);
        r["ContentDialogMinWidth"] = 460.0;
        r["ContentDialogMaxWidth"] = 520.0;
        r["AccentButtonBackground"] = U.B(p.Primary);
        r["AccentButtonBackgroundPointerOver"] = U.B(Pal.Mix(p.Primary, p.On, 0.88));
        r["AccentButtonBackgroundPressed"] = U.B(Pal.Mix(p.Primary, p.On, 0.78));
        r["AccentButtonBackgroundDisabled"] = U.B(Pal.Mix(p.Primary, p.Card, 0.4));
        r["AccentButtonForeground"] = U.B(p.OnPrimary);
        r["AccentButtonForegroundPointerOver"] = U.B(p.OnPrimary);
        r["AccentButtonForegroundPressed"] = U.B(p.OnPrimary);
        r["AccentButtonForegroundDisabled"] = U.B(p.OnPrimary, 0x99);
        r["ButtonBackground"] = U.B(p.High);
        r["ButtonBackgroundPointerOver"] = U.B(p.HighHigh);
        r["ButtonForeground"] = U.B(p.On);
        r["ButtonForegroundPointerOver"] = U.B(p.On);
        r["TextControlBackground"] = U.B(p.Dark ? Pal.Rgb(Pal.Mix(p.High, p.Surface, 0.5)) : 0xFFFDFB);
        r["TextControlBackgroundPointerOver"] = U.B(p.Dark ? p.High : 0xFFFFFF);
        r["TextControlBackgroundFocused"] = U.B(p.Dark ? p.Card : 0xFFFFFF);
        r["TextControlForeground"] = U.B(p.On);
        r["TextControlForegroundFocused"] = U.B(p.On);
        r["TextControlBorderBrushFocused"] = U.B(p.Primary);
        r["TextControlPlaceholderForeground"] = U.B(p.OnVariant);
        r["TextControlPlaceholderForegroundFocused"] = U.B(p.OnVariant);
        return dlg;
    }

    async Task<ContentDialogResult> ShowDialog(ContentDialog dlg)
    {
        _dialogOpen = true;
        try { return await dlg.ShowAsync(); }
        finally { _dialogOpen = false; }
    }
}
