using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Svitlograph.Core;

namespace Svitlograph.Ui;

/// Right-click menu of the tray icon (panel 10): addresses with a tick, Оновити зараз, Налаштування, Вийти.
public sealed class MenuWindow : PopupWindow
{
    static DataService D => DataService.Instance;
    readonly StackPanel _list = new() { Padding = new Thickness(4) };
    Button? _first;

    public MenuWindow() : base("Світлограф: меню", 250)
    {
        _list.XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled;
        _list.TabFocusNavigation = KeyboardNavigationMode.Cycle;
        Root.Children.Add(_list);
    }

    void Build()
    {
        ParkFocus();
        var p = Themes.Current;
        ApplyTheme(p);
        _list.Children.Clear();
        _first = null;
        foreach (var a in D.Settings.Addresses)
        {
            bool sel = a.Id == D.Selected?.Id;
            var id = a.Id;
            var row = U.Cols("a,*,a", Icons.Make("pin", 16, U.B(p.OnVariant)), Text(a.Title, p),
                sel ? Icons.Make("check", 16, U.B(p.OnVariant)) : new Border { Width = 16 });
            row.ColumnSpacing = 10;
            Add(row, p, sel, () => D.Select(id), a.Title + (sel ? ", вибрано" : ""));
        }
        if (D.Settings.Addresses.Count > 0) _list.Children.Add(U.Sep(p));
        Add(Item("upd", "Оновити зараз", p), p, false, () => _ = D.RefreshAsync(), "Оновити зараз");
        Add(Item("set", "Налаштування", p), p, false, Host.OpenSettings, "Налаштування");
        _list.Children.Add(U.Sep(p));
        Add(Item("x", "Вийти", p), p, false, Host.Quit, "Вийти");
    }

    static TextBlock Text(string s, Pal p)
    {
        var t = U.T(s, 13.5, p.On);
        t.TextWrapping = TextWrapping.NoWrap;
        t.TextTrimming = TextTrimming.CharacterEllipsis;
        return t;
    }

    static FrameworkElement Item(string icon, string text, Pal p) =>
        U.Row(10, Icons.Make(icon, 16, U.B(p.OnVariant)), Text(text, p));

    void Add(FrameworkElement content, Pal p, bool selected, Action act, string name)
    {
        var b = PanelWindow.ListItem(content, p, selected);
        b.Padding = new Thickness(10, 7, 10, 7);
        AutomationProperties.SetName(b, name);
        b.Click += (_, _) => { Hide(); act(); };
        _first ??= b;
        _list.Children.Add(b);
    }

    public void OpenAt(Native.POINT pt)
    {
        Build();
        ShowNear(pt, atPoint: true);
    }

    protected override void Focus() => _first?.Focus(FocusState.Pointer);
}
