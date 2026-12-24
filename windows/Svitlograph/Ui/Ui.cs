using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Svitlograph.Core;
using Windows.UI;
using Windows.UI.Text;

namespace Svitlograph.Ui;

/// Small helpers to build the UI in code.
public static class U
{
    public static SolidColorBrush B(uint rgb, byte a = 255) => new(Pal.C(rgb, a));
    public static SolidColorBrush B(Color c) => new(c);

    public static double Fs(double size) => size * DebugOptions.Current.TextScale;

    public static TextBlock T(string text, double size, uint color, FontWeight? weight = null, double opacity = 1)
        => new()
        {
            Text = text,
            FontSize = Fs(size),
            Foreground = B(color),
            FontWeight = weight ?? FontWeights.Normal,
            Opacity = opacity,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.None,
        };

    public static readonly FontWeight SemiBold = FontWeights.SemiBold;
    public static readonly FontWeight Bold = FontWeights.Bold;
    public static readonly FontWeight Black = new() { Weight = 800 };

    public static Border Card(UIElement child, uint bg, Thickness padding, double radius = 8) => new()
    {
        Background = B(bg),
        CornerRadius = new CornerRadius(radius),
        Padding = padding,
        Child = child,
    };

    public static StackPanel Row(double spacing, params UIElement[] items)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Spacing = spacing, VerticalAlignment = VerticalAlignment.Center };
        foreach (var i in items) p.Children.Add(i);
        return p;
    }

    public static StackPanel Col(double spacing, params UIElement[] items)
    {
        var p = new StackPanel { Orientation = Orientation.Vertical, Spacing = spacing };
        foreach (var i in items) p.Children.Add(i);
        return p;
    }

    /// Grid with columns; "*" = star, "a" = auto, number = pixels.
    public static Grid Cols(string spec, params UIElement[] items)
    {
        var g = new Grid();
        var parts = spec.Split(',');
        foreach (var p in parts)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = p == "*" ? new GridLength(1, GridUnitType.Star)
                    : p == "a" ? GridLength.Auto
                    : new GridLength(double.Parse(p, System.Globalization.CultureInfo.InvariantCulture)),
            });
        }
        for (int i = 0; i < items.Length; i++)
        {
            Grid.SetColumn((FrameworkElement)items[i], i);
            if (items[i] is FrameworkElement fe && fe.VerticalAlignment == VerticalAlignment.Stretch)
                fe.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(items[i]);
        }
        return g;
    }

    /// A Windows toggle without the On/Off text, coloured with the theme's primary.
    public static ToggleSwitch Toggle(bool on, Pal p, string name)
    {
        var t = new ToggleSwitch { IsOn = on, OnContent = "", OffContent = "", MinWidth = 0, Width = 40, Margin = new Thickness(0) };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(t, name);
        var r = t.Resources;
        r["ToggleSwitchFillOn"] = B(p.Primary);
        r["ToggleSwitchFillOnPointerOver"] = B(p.Primary);
        r["ToggleSwitchFillOnPressed"] = B(p.Primary);
        r["ToggleSwitchKnobFillOn"] = B(p.OnPrimary);
        r["ToggleSwitchKnobFillOnPointerOver"] = B(p.OnPrimary);
        r["ToggleSwitchKnobFillOnPressed"] = B(p.OnPrimary);
        r["ToggleSwitchStrokeOff"] = B(p.OnVariant);
        r["ToggleSwitchStrokeOffPointerOver"] = B(p.On);
        r["ToggleSwitchKnobFillOff"] = B(p.OnVariant);
        r["ToggleSwitchKnobFillOffPointerOver"] = B(p.On);
        r["ToggleSwitchFillOff"] = new SolidColorBrush(Colors.Transparent);
        r["ToggleSwitchFillOffPointerOver"] = B(p.High);
        r["ToggleSwitchContainerBackground"] = new SolidColorBrush(Colors.Transparent);
        return t;
    }

    /// A flat button with the theme's colours (accent = primary fill).
    public static Button Btn(UIElement content, Pal p, bool accent = false, bool subtle = false, string? name = null)
    {
        var bg = accent ? B(p.Primary) : subtle ? new SolidColorBrush(Colors.Transparent) : B(p.High);
        var fg = accent ? B(p.OnPrimary) : subtle ? B(p.OnVariant) : B(p.On);
        var b = new Button
        {
            Content = content,
            Background = bg,
            Foreground = fg,
            BorderThickness = new Thickness(subtle ? 0 : 1),
            BorderBrush = subtle ? null : B(p.Dark ? 0xFFFFFFu : 0x3A2A20u, 0x16),
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(subtle ? 8 : 14, 5, subtle ? 8 : 14, 6),
            MinHeight = 32,
            FontSize = Fs(13.5),
            FontWeight = SemiBold,
        };
        var hover = accent ? Pal.Mix(p.Primary, p.On, 0.88) : Pal.Mix(p.HighHigh, p.On, 0.92);
        var press = accent ? Pal.Mix(p.Primary, p.On, 0.78) : Pal.Mix(p.HighHigh, p.On, 0.85);
        b.Resources["ButtonBackground"] = bg;
        b.Resources["ButtonBackgroundPointerOver"] = B(hover);
        b.Resources["ButtonBackgroundPressed"] = B(press);
        b.Resources["ButtonForeground"] = fg;
        b.Resources["ButtonForegroundPointerOver"] = fg;
        b.Resources["ButtonForegroundPressed"] = fg;
        b.Resources["ButtonBorderBrushPointerOver"] = b.BorderBrush ?? new SolidColorBrush(Colors.Transparent);
        b.Resources["ButtonBorderBrushPressed"] = b.BorderBrush ?? new SolidColorBrush(Colors.Transparent);
        name ??= FirstText(content);
        if (name != null) Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(b, name);
        return b;
    }

    /// The first text inside some content, for Narrator names of buttons built from panels.
    public static string? FirstText(UIElement? e) => e switch
    {
        TextBlock t => t.Text,
        Panel p => p.Children.Select(FirstText).FirstOrDefault(s => !string.IsNullOrEmpty(s)),
        Border b => FirstText(b.Child),
        _ => null,
    };

    public static Rectangle Sep(Pal p) => new()
    {
        Height = 1,
        Fill = B(p.Dark ? 0xFFFFFFu : 0x3A2A20u, (byte)(p.Dark ? 0x12 : 0x14)),
        Margin = new Thickness(6, 4, 6, 4),
    };
}

/// The fixed 00–24 bar: power = bar colour, outage = rose with a diagonal hatch, possible = yellow outline + tint.
public static class BarView
{
    public static FrameworkElement Make(DaySchedule? day, double width, double height, Pal p, DateTimeOffset? now, uint behind)
    {
        var root = new Grid { Width = width, Height = height };
        var bar = new Grid { ColumnSpacing = 2 };
        root.Children.Add(bar);
        if (day is null) return root;

        var runs = day.Intervals();
        int nowMin = now is { } n ? Kyiv.MinuteOfDay(n) : -1;
        for (int i = 0; i < runs.Count; i++)
        {
            var r = runs[i];
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(r.ToSlot - r.FromSlot, GridUnitType.Star) });
            double big = height / 2, small = 3;
            var radius = runs.Count == 1 ? new CornerRadius(big)
                : i == 0 ? new CornerRadius(big, small, small, big)
                : i == runs.Count - 1 ? new CornerRadius(small, big, big, small)
                : new CornerRadius(small);
            var seg = Segment(r.Power, p, radius, height, behind);
            if (now != null && r.ToSlot * 30 <= nowMin) seg.Opacity = 0.45;
            Grid.SetColumn(seg, i);
            bar.Children.Add(seg);
        }

        if (now is { } t)
        {
            double x = Math.Round(Kyiv.MinuteOfDay(t) / 1440.0 * width);
            var line = new Border
            {
                Width = 7, Height = height + 12,
                Background = U.B(p.On),
                BorderBrush = U.B(behind),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(3),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(x - 3.5, -6, 0, -6),
            };
            root.Children.Add(line);
        }
        return root;
    }

    static FrameworkElement Segment(Power power, Pal p, CornerRadius radius, double height, uint behind)
    {
        switch (power)
        {
            case Power.On:
                return new Border { Background = U.B(p.Bar), CornerRadius = radius };
            case Power.Maybe:
                return new Border
                {
                    Background = U.B(Pal.Mix(p.Yellow, behind, 0.30)),
                    BorderBrush = U.B(p.Yellow),
                    BorderThickness = new Thickness(1.5),
                    CornerRadius = radius,
                };
            default:
                // Diagonal stripes as one path (one stroke, nothing added or removed during layout),
                // clipped to the segment.
                var sb = new System.Text.StringBuilder();
                var ci = System.Globalization.CultureInfo.InvariantCulture;
                for (double x = -height; x < 420; x += 8.5)
                    sb.Append(ci, $"M{x:0.##},{height + 1:0.##}L{x + height + 2:0.##},-1");
                var hatch = new Microsoft.UI.Xaml.Shapes.Path
                {
                    Data = (Geometry)Microsoft.UI.Xaml.Markup.XamlBindingHelper.ConvertValue(typeof(Geometry), sb.ToString()),
                    Stroke = U.B(p.OnEc, 0x4D),
                    StrokeThickness = 2,
                    IsHitTestVisible = false,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                };
                var g = new Grid { Background = U.B(p.Ec), CornerRadius = radius };
                var clipHost = new Grid();
                clipHost.Children.Add(hatch);
                g.Children.Add(clipHost);
                clipHost.SizeChanged += (_, e) =>
                    clipHost.Clip = new RectangleGeometry { Rect = new Windows.Foundation.Rect(0, 0, e.NewSize.Width, e.NewSize.Height) };
                return g;
        }
    }

    /// "06:00–09:00" chips under a bar; past ones faded and struck through.
    public static FrameworkElement Chips(DaySchedule day, Pal p, DateTimeOffset? now, uint behind)
    {
        var wrap = new WrapPanel { HorizontalSpacing = 5, VerticalSpacing = 5 };
        int nowMin = now is { } n ? Kyiv.MinuteOfDay(n) : -1;
        foreach (var r in day.OffIntervals())
        {
            bool maybe = r.Power == Power.Maybe;
            var tb = U.T(maybe ? $"{r.Range} можливе" : r.Range, 12, maybe ? p.On : p.OnEc, new FontWeight { Weight = 650 });
            tb.TextWrapping = TextWrapping.NoWrap;
            bool past = now != null && r.ToSlot * 30 <= nowMin;
            if (past) tb.TextDecorations = TextDecorations.Strikethrough;
            var chip = new Border
            {
                Child = tb,
                Padding = new Thickness(8, 3, 8, 4),
                CornerRadius = new CornerRadius(5),
                Background = maybe ? U.B(Pal.Mix(p.Yellow, behind, 0.28)) : U.B(p.Ec),
                BorderBrush = maybe ? U.B(p.Yellow) : null,
                BorderThickness = new Thickness(maybe ? 1.5 : 0),
                Opacity = past ? 0.45 : 1,
            };
            wrap.Children.Add(chip);
        }
        return wrap;
    }
}

/// Minimal wrapping panel (WinUI has none built in).
public sealed class WrapPanel : Panel
{
    public double HorizontalSpacing { get; set; }
    public double VerticalSpacing { get; set; }

    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size available)
    {
        double x = 0, y = 0, lineH = 0, maxW = 0;
        foreach (var c in Children)
        {
            c.Measure(new Windows.Foundation.Size(available.Width, double.PositiveInfinity));
            var s = c.DesiredSize;
            if (x > 0 && x + s.Width > available.Width) { y += lineH + VerticalSpacing; x = 0; lineH = 0; }
            x += s.Width + HorizontalSpacing;
            lineH = Math.Max(lineH, s.Height);
            maxW = Math.Max(maxW, x - HorizontalSpacing);
        }
        return new Windows.Foundation.Size(double.IsInfinity(available.Width) ? maxW : Math.Min(maxW, available.Width), y + lineH);
    }

    protected override Windows.Foundation.Size ArrangeOverride(Windows.Foundation.Size final)
    {
        double x = 0, y = 0, lineH = 0;
        foreach (var c in Children)
        {
            var s = c.DesiredSize;
            if (x > 0 && x + s.Width > final.Width) { y += lineH + VerticalSpacing; x = 0; lineH = 0; }
            c.Arrange(new Windows.Foundation.Rect(x, y, s.Width, s.Height));
            x += s.Width + HorizontalSpacing;
            lineH = Math.Max(lineH, s.Height);
        }
        return final;
    }
}
