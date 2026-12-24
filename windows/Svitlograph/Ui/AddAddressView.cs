using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Svitlograph.Core;

namespace Svitlograph.Ui;

/// Нова адреса (panel 9): street with suggestions, then the house with quick picks; or the queue directly.
public sealed class AddAddressView : StackPanel
{
    public sealed record Choice(string Name, string Street, string House, string Queue);

    static DataService D => DataService.Instance;
    readonly Pal _p;
    readonly Button _byAddress, _byQueue;
    readonly StackPanel _addressPane = new(), _queuePane = new();
    readonly AutoSuggestBox _street = new() { PlaceholderText = "Почніть вводити назву вулиці" };
    readonly TextBox _house = new() { PlaceholderText = "Номер будинку" };
    readonly WrapPanel _houses = new() { HorizontalSpacing = 6, VerticalSpacing = 6, Margin = new Thickness(0, 8, 0, 0) };
    readonly TextBox _name = new() { PlaceholderText = "Наприклад, Дім" };
    readonly WrapPanel _names = new() { HorizontalSpacing = 6, VerticalSpacing = 6, Margin = new Thickness(0, 8, 0, 0) };
    readonly StackPanel _found = new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 12, 0, 0) };
    readonly TextBlock _status;
    readonly WrapPanel _queues = new() { HorizontalSpacing = 14, VerticalSpacing = 6 };

    IReadOnlyList<AddressRow>? _rows;
    string? _streetChosen;
    string? _queueFound;
    string? _queuePicked;
    bool _modeQueue;

    public event Action<bool>? CanAddChanged;
    public bool CanAdd => Result != null;

    public Choice? Result => _modeQueue
        ? _queuePicked is { } q ? new Choice(_name.Text, "", "", q) : null
        : _streetChosen != null && !string.IsNullOrEmpty(_queueFound) ? new Choice(_name.Text, _streetChosen, _house.Text.Trim(), _queueFound!) : null;

    public AddAddressView(Pal p)
    {
        _p = p;
        Width = 412;
        _status = U.T("", 12.5, p.OnVariant);
        _status.Margin = new Thickness(0, 6, 0, 0);
        _status.RegisterPropertyChangedCallback(TextBlock.TextProperty,
            (_, _) => _status.Visibility = _status.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed);
        _status.Visibility = Visibility.Collapsed;

        // "За адресою / За чергою" switch
        var seg = new Grid { ColumnSpacing = 3, Padding = new Thickness(3), Background = U.B(p.High), CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 0, 4) };
        seg.ColumnDefinitions.Add(new ColumnDefinition());
        seg.ColumnDefinitions.Add(new ColumnDefinition());
        _byAddress = SegButton("За адресою");
        _byQueue = SegButton("За чергою");
        Grid.SetColumn(_byQueue, 1);
        seg.Children.Add(_byAddress);
        seg.Children.Add(_byQueue);
        _byAddress.Click += (_, _) => SetMode(false);
        _byQueue.Click += (_, _) => SetMode(true);
        Children.Add(seg);

        AutomationProperties.SetName(_street, "Вулиця");
        AutomationProperties.SetName(_house, "Будинок");
        AutomationProperties.SetName(_name, "Назва, необов'язково");
        _street.FontSize = U.Fs(13.5);
        _house.FontSize = U.Fs(13.5);
        _name.FontSize = U.Fs(13.5);
        _street.TextChanged += StreetTyped;
        _street.SuggestionChosen += (_, e) => ChooseStreet(e.SelectedItem as string);
        _street.QuerySubmitted += (_, e) => ChooseStreet((e.ChosenSuggestion as string) ?? Streets(_street.Text).FirstOrDefault());
        _house.TextChanged += (_, _) => HouseTyped();
        _house.IsEnabled = false;

        _addressPane.Children.Add(SettingsWindow.Label("Вулиця", p));
        _addressPane.Children.Add(_street);
        _addressPane.Children.Add(SettingsWindow.Label("Будинок", p));
        _addressPane.Children.Add(_house);
        _addressPane.Children.Add(_houses);
        _addressPane.Children.Add(_status);

        _queuePane.Children.Add(SettingsWindow.Label("Черга", p));
        _queuePane.Children.Add(_queues);
        for (int i = 1; i <= 6; i++)
        {
            // Pairs stay together: 1.1 1.2 · 2.1 2.2 · …
            var pair = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            foreach (var q in new[] { $"{i}.1", $"{i}.2" })
            {
                var b = SettingsWindow.Chip(q, p);
                b.MinWidth = 56;
                b.MinHeight = 34;
                AutomationProperties.SetName(b, "Черга " + q);
                b.Click += (_, _) => { _queuePicked = q; PaintQueues(); Changed(); };
                pair.Children.Add(b);
            }
            _queues.Children.Add(pair);
        }
        _queuePane.Visibility = Visibility.Collapsed;

        Children.Add(_addressPane);
        Children.Add(_queuePane);
        Children.Add(SettingsWindow.Label("Назва (необов'язково)", p));
        Children.Add(_name);
        Children.Add(_names);
        foreach (var n in D.FreeNames())
        {
            var c = SettingsWindow.Chip(n, p);
            c.Click += (_, _) => { _name.Text = n; _name.SelectionStart = n.Length; };
            _names.Children.Add(c);
        }
        Children.Add(_found);
        SetMode(false);
    }

    Button SegButton(string text)
    {
        var b = new Button
        {
            Content = U.T(text, 13, _p.OnVariant, U.SemiBold),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MinHeight = 30,
            Padding = new Thickness(8, 4, 8, 4),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(4),
        };
        return b;
    }

    void SetMode(bool queue)
    {
        _modeQueue = queue;
        foreach (var (b, on) in new[] { (_byAddress, !queue), (_byQueue, queue) })
        {
            b.Background = on ? U.B(_p.Surface) : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            b.Resources["ButtonBackground"] = b.Background;
            b.Resources["ButtonBackgroundPointerOver"] = on ? U.B(_p.Surface) : U.B(_p.HighHigh);
            ((TextBlock)b.Content).Foreground = U.B(on ? _p.On : _p.OnVariant);
            AutomationProperties.SetName(b, ((TextBlock)b.Content).Text + (on ? ", вибрано" : ""));
        }
        _addressPane.Visibility = queue ? Visibility.Collapsed : Visibility.Visible;
        _queuePane.Visibility = queue ? Visibility.Visible : Visibility.Collapsed;
        PaintQueues();
        Changed();
    }

    public async void Start()
    {
        _status.Text = "Завантажую список адрес…";
        try
        {
            _rows = await D.AddressRowsAsync();
            _status.Text = "";
            if (_street.Text.Length > 0) StreetTyped(_street, null);
        }
        catch (Exception e)
        {
            Log.Write("addresses: " + e.Message);
            _status.Text = "Не вдалося завантажити список адрес. Перевірте інтернет або оберіть чергу вручну.";
        }
    }

    List<string> Streets(string text) => _rows == null ? [] : AddressBook.Streets(_rows, text);

    void StreetTyped(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs? e)
    {
        if (e != null && e.Reason != AutoSuggestionBoxTextChangeReason.UserInput) return;
        _streetChosen = null;
        _house.IsEnabled = false;
        _houses.Children.Clear();
        _queueFound = null;
        var text = _street.Text.Trim();
        _street.ItemsSource = text.Length >= 2 ? Streets(text) : null;
        if (_rows != null) _status.Text = text.Length >= 2 && Streets(text).Count == 0 ? "Такої вулиці не знайдено. Спробуйте інакше або оберіть чергу." : "";
        Changed();
    }

    void ChooseStreet(string? street)
    {
        if (street is null || _rows is null) return;
        _street.Text = street;
        _streetChosen = street;
        _house.IsEnabled = true;
        _status.Text = "";
        HouseTyped();
        _house.Focus(FocusState.Programmatic);
    }

    void HouseTyped()
    {
        _houses.Children.Clear();
        _queueFound = null;
        if (_streetChosen is null || _rows is null) { Changed(); return; }
        var typed = _house.Text.Trim();
        var all = AddressBook.Houses(_rows, _streetChosen);
        var picks = (typed.Length == 0 ? all : all.Where(h => h.StartsWith(typed, StringComparison.OrdinalIgnoreCase))).Take(8);
        foreach (var h in picks)
        {
            var c = SettingsWindow.Chip(h, _p, on: string.Equals(h, typed, StringComparison.OrdinalIgnoreCase));
            AutomationProperties.SetName(c, "Будинок " + h);
            c.Click += (_, _) => { _house.Text = h; _house.SelectionStart = h.Length; };
            _houses.Children.Add(c);
        }
        if (typed.Length > 0)
        {
            var row = AddressBook.Find(_rows, _streetChosen, typed);
            if (row is null) _status.Text = "Такого будинку немає в таблиці. Перевірте номер або оберіть чергу.";
            else if (row.Queue.Length == 0) _status.Text = "Ця адреса не вимикається за погодинним графіком.";
            else { _status.Text = ""; _queueFound = row.Queue; }
        }
        else _status.Text = "";
        Changed();
    }

    void PaintQueues()
    {
        foreach (var pair in _queues.Children.OfType<StackPanel>())
        {
            foreach (var b in pair.Children.OfType<Button>())
            {
                var q = ((TextBlock)b.Content).Text;
                bool on = q == _queuePicked;
                b.Background = U.B(on ? _p.Primary : _p.High);
                b.Resources["ButtonBackground"] = b.Background;
                b.Resources["ButtonBackgroundPointerOver"] = U.B(on ? _p.Primary : _p.HighHigh);
                ((TextBlock)b.Content).Foreground = U.B(on ? _p.OnPrimary : _p.On);
            }
        }
    }

    void Changed()
    {
        _found.Children.Clear();
        var q = _modeQueue ? _queuePicked : _queueFound;
        if (!string.IsNullOrEmpty(q))
        {
            _found.Children.Add(Icons.Make("check", 16, U.B(_p.Primary)));
            var t = new TextBlock { FontSize = U.Fs(13), Foreground = U.B(_p.OnVariant) };
            t.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = _modeQueue ? "Обрано: " : "Знайдено: " });
            t.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "черга " + q, FontWeight = U.Bold, Foreground = U.B(_p.On) });
            _found.Children.Add(t);
            AutomationProperties.SetName(_found, t.Inlines.OfType<Microsoft.UI.Xaml.Documents.Run>().Aggregate("", (s, r) => s + r.Text));
            AutomationProperties.SetLiveSetting(_found, Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        }
        CanAddChanged?.Invoke(CanAdd);
    }
}
