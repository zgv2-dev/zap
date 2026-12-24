using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Svitlograph.Core;
using Svitlograph.Ui;

namespace Svitlograph.Widgets;

/// The 00–24 bar as a PNG data URI for Adaptive Cards (they have no drawing primitives).
public static class BarImage
{
    static Color C(uint rgb, int a = 255) => Color.FromArgb(a, (int)(rgb >> 16 & 255), (int)(rgb >> 8 & 255), (int)(rgb & 255));

    /// `w`×`h` logical px drawn at 2x; `behind` is the card colour (for the now-line halo and tints).
    public static string DataUri(DaySchedule? day, Pal p, DateTimeOffset? now, uint behind, int w = 300, int h = 12)
    {
        const int k = 2;
        int pad = 4; // room for the now line above and below
        using var bmp = new Bitmap(w * k, (h + 2 * pad) * k, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            g.ScaleTransform(k, k);
            float top = pad;
            if (day is null)
            {
                using var empty = new SolidBrush(C(p.OnVariant, 40));
                Fill(g, empty, 0, top, w, h, h / 2f, h / 2f);
            }
            else
            {
                var runs = day.Intervals();
                int nowMin = now is { } n ? Kyiv.MinuteOfDay(n) : -1;
                float gap = 2;
                float total = w - gap * (runs.Count - 1);
                float x = 0;
                for (int i = 0; i < runs.Count; i++)
                {
                    var r = runs[i];
                    float sw = total * (r.ToSlot - r.FromSlot) / 48f;
                    float rl = i == 0 ? h / 2f : 3, rr = i == runs.Count - 1 ? h / 2f : 3;
                    int alpha = now != null && r.ToSlot * 30 <= nowMin ? 115 : 255;
                    using var path = Rounded(x, top, sw, h, rl, rr);
                    switch (r.Power)
                    {
                        case Power.On:
                            using (var b = new SolidBrush(C(p.Bar, alpha))) g.FillPath(b, path);
                            break;
                        case Power.Maybe:
                            using (var b = new SolidBrush(Color.FromArgb(alpha, Pal.Mix(p.Yellow, behind, 0.3).R, Pal.Mix(p.Yellow, behind, 0.3).G, Pal.Mix(p.Yellow, behind, 0.3).B))) g.FillPath(b, path);
                            using (var pen = new Pen(C(p.Yellow, alpha), 1.5f)) g.DrawPath(pen, Rounded(x + .75f, top + .75f, sw - 1.5f, h - 1.5f, Math.Max(1, rl - .75f), Math.Max(1, rr - .75f)));
                            break;
                        default:
                            using (var b = new SolidBrush(C(p.Ec, alpha))) g.FillPath(b, path);
                            var clip = g.Clip;
                            g.SetClip(path);
                            using (var pen = new Pen(C(p.OnEc, alpha * 77 / 255), 2))
                                for (float hx = x - h; hx < x + sw + h; hx += 8.5f) g.DrawLine(pen, hx, top + h + 1, hx + h + 2, top - 1);
                            g.Clip = clip;
                            break;
                    }
                    x += sw + gap;
                }
                if (now is { } t)
                {
                    float nx = Kyiv.MinuteOfDay(t) / 1440f * w;
                    using var halo = new SolidBrush(C(behind));
                    Fill(g, halo, nx - 3.5f, 0, 7, h + 2 * pad, 3, 3);
                    using var line = new SolidBrush(C(p.On));
                    Fill(g, line, nx - 1.5f, 2, 3, h + 2 * pad - 4, 1.5f, 1.5f);
                }
            }
        }
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
    }

    /// A solid colour swatch (used as the card background so the widget follows the theme).
    public static string Swatch(uint rgb)
    {
        using var bmp = new Bitmap(8, 8, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp)) g.Clear(C(rgb));
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
    }

    static void Fill(Graphics g, Brush b, float x, float y, float w, float h, float rl, float rr)
    {
        using var p = Rounded(x, y, w, h, rl, rr);
        g.FillPath(b, p);
    }

    static GraphicsPath Rounded(float x, float y, float w, float h, float rl, float rr)
    {
        var p = new GraphicsPath();
        rl = Math.Min(rl, Math.Min(w / 2, h / 2));
        rr = Math.Min(rr, Math.Min(w / 2, h / 2));
        if (rl <= 0.01f && rr <= 0.01f) { p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
        p.AddArc(x, y, 2 * rl, 2 * rl, 180, 90);
        p.AddArc(x + w - 2 * rr, y, 2 * rr, 2 * rr, 270, 90);
        p.AddArc(x + w - 2 * rr, y + h - 2 * rr, 2 * rr, 2 * rr, 0, 90);
        p.AddArc(x, y + h - 2 * rl, 2 * rl, 2 * rl, 90, 90);
        p.CloseFigure();
        return p;
    }
}
