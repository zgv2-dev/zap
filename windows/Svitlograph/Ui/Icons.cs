using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Svitlograph.Ui;

/// The thin rounded outline icons of screens.html (the `I` object), on a 24 grid, stroke 1.8.
public static class Icons
{
    static string Circle(double cx, double cy, double r) => string.Format(CultureInfo.InvariantCulture,
        "M{0},{1} a{2},{2} 0 1 0 {3},0 a{2},{2} 0 1 0 {4},0 z", cx - r, cy, r, 2 * r, -2 * r);

    public const string BoltPath = "M13.2 3.5L6 13.3h5.2l-.6 7.2L18 10.7h-5.3z";
    public const string NoBoltPath = "M10.8 6.8l2.4-3.3-.5 7.2H18l-2 2.7M13.7 16.4l-3.1 4.1.6-7.2H6l1.9-2.6M4.5 4.5l15 15";

    public static readonly Dictionary<string, string> Paths = new()
    {
        ["bolt"] = BoltPath,
        ["boltf"] = BoltPath,
        ["nobolt"] = NoBoltPath,
        ["pin"] = "M12 21.2c-1 0-7-5.4-7-11.2a7 7 0 0 1 14 0c0 5.8-6 11.2-7 11.2z " + Circle(12, 10, 2.4),
        ["down"] = "M7 10c1.5 1.8 3.5 4 5 4s3.5-2.2 5-4",
        ["up"] = "M7 14c1.5-1.8 3.5-4 5-4s3.5 2.2 5 4",
        ["set"] = "M4 7h8.5M17.5 7H20M4 17h2.5M11.5 17H20 " + Circle(15, 7, 2.5) + " " + Circle(9, 17, 2.5),
        ["bell"] = "M6.5 16.5V11a5.5 5.5 0 0 1 11 0v5.5l1.5 1.8h-14z M10.2 20.6c.9.7 2.7.7 3.6 0",
        ["check"] = "M5.5 12.5l4 4 9-9",
        ["plus"] = "M12 5.5v13M5.5 12h13",
        ["pen"] = "M5 19l1-4.2L15.3 5.5a2.2 2.2 0 0 1 3.2 3.2L9.2 18z",
        ["x"] = "M7 7l10 10M17 7L7 17",
        ["pwr"] = "M12 4v7 M7.2 7.2a6.8 6.8 0 1 0 9.6 0",
        ["upd"] = "M19 12a7 7 0 1 1-2.1-5 M17.5 3.8v3.6h-3.6",
        ["info"] = Circle(12, 12, 8.5) + " M12 11v5.5M12 7.8v.2",
    };

    static Geometry Geo(string d) => (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), d);

    /// An icon `size` px square in `brush`; filled for "boltf".
    public static FrameworkElement Make(string name, double size, Brush brush)
    {
        var path = new Microsoft.UI.Xaml.Shapes.Path
        {
            Data = Geo(Paths[name]),
            Stroke = brush,
            StrokeThickness = 1.8,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Fill = name == "boltf" ? brush : null,
        };
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(path);
        return new Viewbox { Width = size, Height = size, Child = canvas, IsHitTestVisible = false };
    }
}
