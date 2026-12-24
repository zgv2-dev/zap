using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;

namespace Svitlograph.Ui;

public enum TrayState { On, Off, Maybe, Offline, Empty }

/// Draws the tray glyphs (and other small bitmaps) from the 24-grid icon paths with GDI+.
public static class Glyphs
{
    /// SVG path subset used by the bolt icons: M L H V Z and their relative forms, with implicit repeats.
    public static GraphicsPath ParsePath(string d, float scale)
    {
        var gp = new GraphicsPath();
        var toks = Tokenize(d);
        int i = 0;
        char cmd = 'M';
        float x = 0, y = 0, sx = 0, sy = 0;
        bool open = false;
        PointF? last = null;
        float Num() => float.Parse(toks[i++], CultureInfo.InvariantCulture);
        while (i < toks.Count)
        {
            if (char.IsLetter(toks[i][0])) cmd = toks[i++][0];
            switch (cmd)
            {
                case 'M' or 'm':
                {
                    float nx = Num(), ny = Num();
                    if (cmd == 'm') { nx += x; ny += y; }
                    x = nx; y = ny; sx = x; sy = y;
                    gp.StartFigure(); open = true; last = new PointF(x * scale, y * scale);
                    cmd = cmd == 'M' ? 'L' : 'l';
                    break;
                }
                case 'L' or 'l' or 'H' or 'h' or 'V' or 'v':
                {
                    float nx = x, ny = y;
                    if (cmd is 'L' or 'l') { nx = Num(); ny = Num(); if (cmd == 'l') { nx += x; ny += y; } }
                    else if (cmd is 'H' or 'h') { nx = Num(); if (cmd == 'h') nx += x; }
                    else { ny = Num(); if (cmd == 'v') ny += y; }
                    var p = new PointF(nx * scale, ny * scale);
                    gp.AddLine(last ?? p, p);
                    last = p; x = nx; y = ny;
                    break;
                }
                case 'Z' or 'z':
                    if (open) gp.CloseFigure();
                    x = sx; y = sy; last = new PointF(x * scale, y * scale);
                    open = false;
                    if (i < toks.Count && !char.IsLetter(toks[i][0])) i++; // ignore stray numbers
                    break;
                default:
                    i++;
                    break;
            }
        }
        return gp;
    }

    static List<string> Tokenize(string d)
    {
        var o = new List<string>();
        int i = 0;
        while (i < d.Length)
        {
            char c = d[i];
            if (char.IsLetter(c)) { o.Add(c.ToString()); i++; continue; }
            if (c is ' ' or ',' or '\t' or '\n') { i++; continue; }
            int s = i;
            if (c is '-' or '+') i++;
            bool dot = false;
            while (i < d.Length && (char.IsDigit(d[i]) || (d[i] == '.' && !dot)))
            {
                if (d[i] == '.') dot = true;
                i++;
            }
            o.Add(d[s..i]);
        }
        return o;
    }

    static Color Argb(uint rgb, int a = 255) => Color.FromArgb(a, (int)(rgb >> 16 & 255), (int)(rgb >> 8 & 255), (int)(rgb & 255));

    /// The tray glyph at `px` pixels for a light or dark taskbar.
    public static Bitmap Tray(TrayState state, int px, bool darkTaskbar)
    {
        var bmp = new Bitmap(px, px, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);
        float s = px / 24f;
        uint ink = darkTaskbar ? 0xEEEEEEu : 0x2A201Au;
        uint warm = darkTaskbar ? 0xFFD27Au : 0xD98A2Bu;
        float stroke = Math.Max(1.25f, 2.0f * s);

        void StrokePath(string d, Color c)
        {
            using var gp = ParsePath(d, s);
            using var pen = new Pen(c, stroke) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawPath(pen, gp);
        }
        void FillBolt(Color c)
        {
            using var gp = ParsePath(Icons.BoltPath, s);
            using var br = new SolidBrush(c);
            g.FillPath(br, gp);
            using var pen = new Pen(c, stroke) { LineJoin = LineJoin.Round };
            g.DrawPath(pen, gp);
        }
        void Dot(Color c)
        {
            float cx = 19.6f * s, cy = 18.8f * s, r = 4.6f * s, ring = Math.Max(1f, 1.8f * s);
            g.CompositingMode = CompositingMode.SourceCopy;
            using (var clear = new SolidBrush(Color.Transparent))
                g.FillEllipse(clear, cx - r - ring, cy - r - ring, 2 * (r + ring), 2 * (r + ring));
            g.CompositingMode = CompositingMode.SourceOver;
            using var br = new SolidBrush(c);
            g.FillEllipse(br, cx - r, cy - r, 2 * r, 2 * r);
        }

        switch (state)
        {
            case TrayState.On:
                FillBolt(Argb(warm));
                break;
            case TrayState.Off:
                StrokePath(Icons.NoBoltPath, Argb(ink));
                break;
            case TrayState.Maybe:
                FillBolt(Argb(warm));
                Dot(Argb(darkTaskbar ? 0xFFD27Au : 0xE0A21Au));
                break;
            case TrayState.Offline:
                StrokePath(Icons.BoltPath, Argb(ink, 150));
                Dot(Argb(0x9A8C84));
                break;
            default:
                StrokePath(Icons.BoltPath, Argb(ink, 200));
                break;
        }
        return bmp;
    }

    public static IntPtr TrayIcon(TrayState state, int px, bool darkTaskbar)
    {
        using var bmp = Tray(state, px, darkTaskbar);
        return bmp.GetHicon();
    }
}
