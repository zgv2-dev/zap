using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Svitlograph.Core;

namespace Svitlograph.Ui;

/// The flyout above the tray icon (panels 1, 3–6 of the drawing).
public sealed class PanelWindow : PopupWindow
{
    const double W = 380;
    static DataService D => DataService.Instance;

    readonly StackPanel _main = new();
    Border? _dropdown;
    Button? _combo;

    public PanelWindow() : base("Світлограф", W)
    {
        Root.Children.Add(_main);
        RebuildNow();
    }

#if DEBUG
    /// Raises the error WinUI reports for a failed render from inside a XAML event, to test the restart.
    public void TestFailure()
    {
        var b = new Border();
        b.Loaded += (_, _) => throw new System.Runtime.InteropServices.COMException("test render failure", unchecked((int)0x800F1001));
        _main.Children.Add(b);
    }
#endif

    bool _rebuildQueued;

    /// Rebuilds once the current burst of changes is over. Two rebuilds in one frame threw away a tree
    /// that never rendered, and WinUI then failed ("Invalid attribute value Unknown for property Stroke")
    /// and stopped drawing the whole process.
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

    void RebuildNow()
    {
        ParkFocus();
        var p = Themes.Current;
        ApplyTheme(p);
        var now = DataService.Now;
        _main.Children.Clear();
        _main.Children.Add(Header(p));

        var body = new StackPanel { Spacing = 8, Padding = new Thickness(12, 2, 12, 12) };
        var a = D.Selected;
        if (a is null)
        {
            body.Children.Add(EmptyPrompt(p));
        }
        else
        {
            var s = D.ScheduleFor(a);
            var st = s?.Status(now) ?? NowStatus.None;
            body.Children.Add(Hero(p, a, st, now, s != null));
            // The hero already says "відключень не заплановано" when nothing changes in the known schedule: say it once.
            bool heroSaysNone = st.Power == Power.On && st.ChangesAt is null;
            body.Children.Add(DayCard(p, "Сьогодні", Kyiv.Today(now), s?.TodayOf(now), now, heroSaysNone));
            body.Children.Add(DayCard(p, "Завтра", Kyiv.Today(now).AddDays(1), s?.TomorrowOf(now), null, heroSaysNone));
            body.Children.Add(NotifyRow(p));
        }
        body.Children.Add(Footer(p, now));
        _main.Children.Add(body);

        bool wasOpen = _dropdown != null;
        CloseDropdown(refit: false);
        if (wasOpen) OpenDropdown();
        Refit();
    }

    FrameworkElement Header(Pal p)
    {
        var mark = U.Row(6, Icons.Make("boltf", 17, U.B(p.Yellow)), U.T("Світлограф", 15, p.On, U.Black));
        var a = D.Selected;
        var comboContent = U.Row(6,
            Icons.Make("pin", 15, U.B(p.OnVariant)),
            NoWrap(U.T(a?.Title ?? "Адреса", 13.5, p.On, U.SemiBold)),
            Icons.Make(_dropdown != null ? "up" : "down", 16, U.B(p.OnVariant)));
        var combo = U.Btn(comboContent, p, name: "Адреса: " + (a?.Title ?? "немає"));
        combo.Padding = new Thickness(10, 4, 8, 4);
        combo.MaxWidth = 210;
        combo.Click += (_, _) => { if (_dropdown != null) CloseDropdown(); else OpenDropdown(); };
        _combo = combo;
        var settings = U.Btn(Icons.Make("set", 18, U.B(p.OnVariant)), p, subtle: true, name: "Налаштування");
        settings.Width = 32; settings.Height = 32; settings.Padding = new Thickness(0);
        settings.Click += (_, _) => { Hide(); Host.OpenSettings(); };
        var g = U.Cols("a,*,a,a", mark, new Border(), combo, settings);
        g.ColumnSpacing = 8;
        g.Padding = new Thickness(16, 14, 14, 10);
        return g;
    }

    static TextBlock NoWrap(TextBlock t)
    {
        t.TextWrapping = TextWrapping.NoWrap;
        t.TextTrimming = TextTrimming.CharacterEllipsis;
        return t;
    }

    FrameworkElement EmptyPrompt(Pal p)
    {
        var add = U.Btn(U.Row(6, Icons.Make("plus", 16, U.B(p.OnPrimary)), U.T("Додати адресу", 13.5, p.OnPrimary, U.SemiBold)), p, accent: true);
        add.Click += (_, _) => { Hide(); Host.AddAddress(); };
        add.Margin = new Thickness(0, 6, 0, 0);
        return U.Card(U.Col(4,
            U.T("Додайте адресу", 20, p.OnPc, U.Bold),
            U.T("Вкажіть вулицю й будинок або оберіть чергу, і тут з'явиться графік відключень.", 13, p.OnPc),
            add), p.Pc, new Thickness(16, 14, 16, 16));
    }

    static FrameworkElement Hero(Pal p, SavedAddress a, NowStatus st, DateTimeOffset now, bool hasData)
    {
        uint bg = p.Pc, fg = p.OnPc;
        if (st.Power == Power.Off) { bg = p.Ec; fg = p.OnEc; }
        else if (st.Power == Power.Maybe) { bg = Pal.Rgb(Pal.Mix(p.Yellow, p.Card, 0.34)); fg = p.On; }

        var k = U.T("ЗАРАЗ", 11.5, fg, U.Bold, 0.75);
        k.CharacterSpacing = 50;
        var q = U.T($"черга {a.Queue}", 11.5, fg, U.Bold, 0.75);
        q.HorizontalAlignment = HorizontalAlignment.Right;
        var top = U.Cols("*,a", k, q);
        var big = U.T(st.Label, 30, fg, U.Black);
        big.LineHeight = U.Fs(34);
        big.Margin = new Thickness(0, 2, 0, 0);
        var subText = hasData ? st.Sub(now) : "Графік ще не завантажено";
        if (st.Power is null && hasData) subText = "Графік на сьогодні ще не опубліковано";
        var sub = U.T(subText, 14, fg, U.SemiBold);
        sub.Margin = new Thickness(0, 3, 0, 0);
        var card = U.Card(U.Col(0, top, big, sub), bg, new Thickness(16, 14, 16, 14));
        AutomationProperties.SetName(card, $"Зараз: {st.Label}. {subText}");
        return card;
    }

    static FrameworkElement DayCard(Pal p, string name, DateTime date, DaySchedule? day, DateTimeOffset? now, bool heroSaysNone)
    {
        var head = U.Cols("*,a", U.T(name, 13.5, p.On, U.Bold), U.T(Texts.DayTitle(date), 12, p.OnVariant));
        var col = new StackPanel();
        col.Children.Add(head);
        if (day is null)
        {
            var none = U.T("Графік ще не опубліковано", 12.5, p.OnVariant);
            none.Margin = new Thickness(0, 6, 0, 0);
            col.Children.Add(none);
        }
        else
        {
            var bar = BarView.Make(day, W - 24 - 28, 16, p, now, p.Card);
            bar.Margin = new Thickness(0, 8, 0, 0);
            col.Children.Add(bar);
            col.Children.Add(Ticks(p));
            if (day.OffIntervals().Count > 0) col.Children.Add(BarView.Chips(day, p, now, p.Card));
            else if (!heroSaysNone) col.Children.Add(U.T("Відключень не заплановано", 12.5, p.OnVariant));
        }
        var card = U.Card(col, p.Card, new Thickness(14, 12, 14, 12));
        AutomationProperties.SetName(card, name);
        return card;
    }

    static FrameworkElement Ticks(Pal p)
    {
        var labels = new[] { "00", "06", "12", "18", "24" }.Select(t => (UIElement)U.T(t, 10.5, p.OnVariant)).ToList();
        var items = new List<UIElement>();
        for (int i = 0; i < labels.Count; i++)
        {
            items.Add(labels[i]);
            if (i < labels.Count - 1) items.Add(new Border());
        }
        var g = U.Cols("a,*,a,*,a,*,a,*,a", items.ToArray());
        g.Margin = new Thickness(1, 4, 1, 8);
        return g;
    }

    static FrameworkElement NotifyRow(Pal p)
    {
        var text = U.Col(0, U.T("Сповіщати", 13.5, p.On, U.SemiBold),
            U.T($"{Texts.LeadText(D.LeadMinutes)} до відключення", 12, p.OnVariant));
        var toggle = U.Toggle(D.Settings.Notify, p, "Сповіщати про відключення");
        toggle.Toggled += (_, _) =>
        {
            if (D.Settings.Notify == toggle.IsOn) return;
            D.Settings.Notify = toggle.IsOn;
            D.SaveSettings();
        };
        var g = U.Cols("a,*,a", Icons.Make("bell", 18, U.B(p.OnVariant)), text, toggle);
        g.ColumnSpacing = 10;
        return U.Card(g, p.Card, new Thickness(14, 8, 10, 8));
    }

    static FrameworkElement Footer(Pal p, DateTimeOffset now)
    {
        var tb = new TextBlock { FontSize = U.Fs(11.5), Foreground = U.B(p.OnVariant), TextWrapping = TextWrapping.Wrap, LineHeight = U.Fs(16) };
        if (!D.HasData)
        {
            tb.Text = D.Refreshing || D.LastError is null
                ? "Завантажую графік із zoe.com.ua…"
                : $"Не вдалося завантажити графік: {D.LastError}. {Texts.Source}.";
            return Wrap(tb);
        }
        if (D.Offline)
        {
            tb.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "Офлайн", FontWeight = U.Bold, Foreground = U.B(p.On) });
            tb.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = $" · дані за {Texts.DataTime(D.Cache.FetchedAt, now)}. {Texts.Source}." });
            var dot = new Ellipse { Width = 7, Height = 7, Fill = U.B(p.Yellow), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 5, 0, 0) };
            var g = U.Cols("a,*", dot, tb);
            g.ColumnSpacing = 6;
            ((FrameworkElement)g.Children[0]).VerticalAlignment = VerticalAlignment.Top;
            tb.VerticalAlignment = VerticalAlignment.Top;
            g.Padding = new Thickness(4, 2, 4, 0);
            return g;
        }
        tb.Text = $"Оновлено о {Kyiv.Hhmm(D.Cache.FetchedAt)}. {Texts.Source}, без аварійних відключень.";
        return Wrap(tb);

        static FrameworkElement Wrap(TextBlock t) => new Border { Child = t, Padding = new Thickness(4, 2, 4, 0) };
    }

    // ---- address list (panel 5) ----

    void OpenDropdown()
    {
        var p = Themes.Current;
        var list = new StackPanel { Spacing = 0 };
        list.XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled;
        var now = DataService.Now;
        Button? first = null;
        foreach (var a in D.Settings.Addresses)
        {
            var power = D.ScheduleFor(a)?.Status(now).Power;
            bool sel = a.Id == D.Selected?.Id;
            bool off = power == Power.Off;
            var lead = new Border
            {
                Width = 30, Height = 30, CornerRadius = new CornerRadius(15),
                Background = U.B(off ? p.Ec : p.Pc),
                Child = Icons.Make(off ? "nobolt" : "bolt", 17, U.B(off ? p.OnEc : p.OnPc)),
            };
            var text = U.Col(0, NoWrap(U.T(a.Title, 13.5, p.On, U.Bold)), NoWrap(U.T(a.Detail, 11.5, p.OnVariant)));
            var row = U.Cols("a,*,a", lead, text, sel ? Icons.Make("check", 17, U.B(p.OnVariant)) : new Border { Width = 17 });
            row.ColumnSpacing = 10;
            var item = ListItem(row, p, sel);
            AutomationProperties.SetName(item, $"{a.Title}, {a.Detail}" + (sel ? ", вибрано" : ""));
            var id = a.Id;
            item.Click += (_, _) => { CloseDropdown(); D.Select(id); };
            first ??= item;
            if (sel) first = item;
            list.Children.Add(item);
        }
        if (D.Settings.Addresses.Count > 0) list.Children.Add(U.Sep(p));
        var add = ListItem(U.Row(10, Icons.Make("plus", 17, U.B(p.On)), U.T("Додати адресу", 13.5, p.On, U.SemiBold)), p, false);
        add.Click += (_, _) => { CloseDropdown(); Hide(); Host.AddAddress(); };
        list.Children.Add(add);
        var manage = ListItem(U.Row(10, Icons.Make("set", 17, U.B(p.OnVariant)), U.T("Керувати адресами…", 13.5, p.OnVariant)), p, false);
        manage.Click += (_, _) => { CloseDropdown(); Hide(); Host.OpenSettings(); };
        list.Children.Add(manage);
        first ??= add;

        _dropdown = new Border
        {
            Width = 300,
            Background = U.B(p.Surface),
            CornerRadius = new CornerRadius(8),
            BorderBrush = U.B(p.Dark ? 0xFFFFFFu : 0x3A2A20u, (byte)(p.Dark ? 0x14 : 0x18)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(4),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 48, 12, 0),
            Child = list,
            Translation = DebugOptions.Current.Skip.Contains("shadow") ? default : new System.Numerics.Vector3(0, 0, 32),
            Shadow = DebugOptions.Current.Skip.Contains("shadow") ? null : new ThemeShadow(),
        };
        Root.Children.Add(_dropdown);
        RefreshChevron();
        // Make sure the list fits inside the window.
        Root.Measure(new Windows.Foundation.Size(W, double.PositiveInfinity));
        Refit();
        first.Focus(FocusState.Keyboard);
    }

    void CloseDropdown(bool refit = true)
    {
        if (_dropdown == null) return;
        ParkFocus();
        Root.Children.Remove(_dropdown);
        _dropdown = null;
        RefreshChevron();
        _combo?.Focus(FocusState.Programmatic);
    }

    void RefreshChevron()
    {
        if (_combo?.Content is StackPanel sp && sp.Children.Count == 3)
            sp.Children[2] = Icons.Make(_dropdown != null ? "up" : "down", 16, U.B(Themes.Current.OnVariant));
    }

    internal static Button ListItem(UIElement content, Pal p, bool selected)
    {
        if (selected)
        {
            // Selected: the 3 px primary indicator on the left, like Windows lists.
            var g = new Grid();
            g.Children.Add(content);
            g.Children.Add(new Rectangle
            {
                Width = 3, RadiusX = 1.5, RadiusY = 1.5, Fill = U.B(p.Primary),
                HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-10, 6, 0, 6), IsHitTestVisible = false,
            });
            content = g;
        }
        var b = U.Btn(content, p, subtle: !selected);
        b.Background = selected ? U.B(p.High) : new SolidColorBrush(Colors.Transparent);
        b.Resources["ButtonBackground"] = b.Background;
        b.Resources["ButtonBackgroundPointerOver"] = U.B(selected ? p.HighHigh : p.High);
        b.Resources["ButtonBackgroundPressed"] = U.B(p.HighHigh);
        b.BorderThickness = new Thickness(0);
        b.HorizontalAlignment = HorizontalAlignment.Stretch;
        b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        b.Padding = new Thickness(10, 8, 10, 8);
        b.CornerRadius = new CornerRadius(5);
        return b;
    }

    protected override void OnEscape()
    {
        if (_dropdown != null) CloseDropdown();
        else Hide();
    }

    protected override void Focus() => _combo?.Focus(FocusState.Pointer);

    public override void Hide()
    {
        CloseDropdown(refit: false);
        base.Hide();
    }

    public void Toggle(Native.POINT anchor, bool forceOpen = false)
    {
        if (IsOpen && !forceOpen) { Hide(); return; }
        // The click that took focus away already closed it: don't reopen on the same click.
        if (!forceOpen && (DateTime.UtcNow - HiddenAt).TotalMilliseconds < 350) return;
        RebuildNow();
        ShowNear(anchor, atPoint: false);
    }

    public void Open()
    {
        RebuildNow();
        Native.GetCursorPos(out var pt);
        ShowNear(pt, atPoint: false);
    }
}
