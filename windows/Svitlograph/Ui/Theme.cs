using Windows.UI;

namespace Svitlograph.Ui;

/// One look: the colour roles of design/windows/screens.html (values from themes.html and the phones).
public sealed record Pal(
    bool Dark, uint Primary, uint OnPrimary, uint Pc, uint OnPc, uint Sc, uint OnSc,
    uint Surface, uint Card, uint High, uint HighHigh, uint On, uint OnVariant, uint Outline,
    uint Ec, uint OnEc, uint Bar, uint Yellow)
{
    public static Color C(uint rgb, byte a = 255) => Color.FromArgb(a, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

    /// `t` of `a` over `b` (CSS color-mix(a t, b)).
    public static Color Mix(uint a, uint b, double t)
    {
        var x = C(a); var y = C(b);
        byte M(byte p, byte q) => (byte)Math.Round(p * t + q * (1 - t));
        return Color.FromArgb(255, M(x.R, y.R), M(x.G, y.G), M(x.B, y.B));
    }

    public static uint Rgb(Color c) => (uint)(c.R << 16 | c.G << 8 | c.B);
}

public sealed record ThemeChoice(string Id, string Name, string Sub, Pal Pal);

public static class Themes
{
    static readonly Pal Warm = new(false, 0xEE9A62, 0x3A1A05, 0xFFD9BE, 0x4A2208, 0xFCE7A8, 0x3E2E00,
        0xFFF7F0, 0xFBEDE1, 0xF6E4D5, 0xF0DCCB, 0x3A2A20, 0x7A6557, 0xD9C6B6, 0xF9D2D2, 0x7A1D22, 0xF4A06B, 0xF2B544);
    static readonly Pal WarmDark = new(true, 0xFFB98C, 0x4A2208, 0x6B3B1E, 0xFFE3D0, 0x4A3A20, 0xFFE9B8,
        0x1E1714, 0x2A211C, 0x352A24, 0x40332C, 0xF3E6DC, 0xC9B5A6, 0x8A7567, 0x6E2A2E, 0xFFD9DA, 0xFFB98C, 0xFFD27A);
    static readonly Pal Pink = new(false, 0xE5679B, 0xFFFFFF, 0xFFD6E5, 0x5A1030, 0xF9D9F0, 0x4A1840,
        0xFFF5F8, 0xFCEAF1, 0xF7DDE8, 0xF1D0DE, 0x3B1F2A, 0x7C5A68, 0xE2C3D0, 0xE9D3F5, 0x3D1458, 0xF07AAE, 0xF2B544);
    static readonly Pal PinkDark = new(true, 0xFFA6C9, 0x5A1030, 0x6E2848, 0xFFD9E7, 0x5A2D57, 0xF9D9F0,
        0x1F1418, 0x2B1C22, 0x36242C, 0x422D37, 0xF7E3EB, 0xD5B9C5, 0xA0828F, 0x5B2A6E, 0xF0D7FF, 0xFFA6C9, 0xFFD27A);
    static readonly Pal Bluey = new(false, 0x0057B7, 0xFFFFFF, 0xFFD500, 0x2A2200, 0xFFE873, 0x2A2200,
        0xF5F8FF, 0xE8EEFB, 0xDCE5F7, 0xCFDBF2, 0x0E1F3D, 0x4D5F80, 0xB9C6DD, 0x0E2F66, 0xFFE873, 0xFFC800, 0xE0A21A);
    static readonly Pal BlueyDark = new(true, 0xFFD500, 0x1A1600, 0x0057B7, 0xFFF3B0, 0x2B4A80, 0xFFE873,
        0x0A1628, 0x11213A, 0x1A2D4B, 0x23395C, 0xEAF1FF, 0xA9BBDA, 0x5F769C, 0x3D3410, 0xFFE873, 0xFFD500, 0xFFD27A);
    static readonly Pal Mint = new(false, 0x2FA57A, 0xFFFFFF, 0xBFEBD8, 0x0A3324, 0xD9F0C6, 0x1E3310,
        0xF3FBF7, 0xE4F4EC, 0xD6EDE2, 0xC8E5D7, 0x10291F, 0x4A6B5D, 0xB4D3C5, 0xFFD9CC, 0x4A1A0A, 0x4CC594, 0xE0A21A);
    static readonly Pal RedBlack = new(true, 0xE5262E, 0xFFFFFF, 0x3A0E10, 0xFFD9D9, 0x2E1A1B, 0xFFB3B3,
        0x0B0B0C, 0x161416, 0x211C1E, 0x2C2427, 0xF5F1F1, 0xB8A9AC, 0x6E5E62, 0x2A2A2C, 0xFF5A5F, 0xE5262E, 0xFFD27A);
    static readonly Pal Neon = new(true, 0x39FF6A, 0x001A08, 0x0F3A1C, 0x7DFF9F, 0x12301D, 0x39FF6A,
        0x070A08, 0x0E1410, 0x152019, 0x1C2B21, 0xD8FFE4, 0x7FB592, 0x2F5A3E, 0x3A0A2A, 0xFF4FD8, 0x39FF6A, 0xFFE95C);
    static readonly Pal Dust = new(true, 0xFF9E1F, 0x2A1500, 0x5A3608, 0xFFD08A, 0x4A3510, 0xFFC266,
        0x1A1206, 0x261A0A, 0x33230E, 0x403013, 0xFFE9C2, 0xC9A870, 0x7A5D2E, 0x0F3B44, 0x7FE3F0, 0xFFB347, 0xFFD27A);
    static readonly Pal Amoled = new(true, 0xFFFFFF, 0x000000, 0x262626, 0xFFFFFF, 0x333333, 0xFFFFFF,
        0x000000, 0x0D0D0D, 0x1A1A1A, 0x262626, 0xFFFFFF, 0xA3A3A3, 0x555555, 0x2A2A2A, 0xFFFFFF, 0xFFFFFF, 0xFFD27A);

    public static readonly ThemeChoice[] All =
    [
        new("system", "Як у Windows", "світла/темна", Warm),
        new("warm", "Тепла пастель", "", Warm),
        new("warmdark", "Тепла пастель", "темна", WarmDark),
        new("pink", "Рожева", "", Pink),
        new("pinkdark", "Рожева", "темна", PinkDark),
        new("bluey", "Синьо-жовта", "", Bluey),
        new("blueydark", "Синьо-жовта", "темна", BlueyDark),
        new("mint", "Мʼята", "", Mint),
        new("redblack", "Червоно-чорна", "", RedBlack),
        new("neon", "Неон 2077", "", Neon),
        new("br2049", "Пустка 2049", "", Dust),
        new("amoled", "Чорна AMOLED", "", Amoled),
    ];

    /// Windows "app mode" (Settings › Personalization › Colors).
    public static bool WindowsAppsDark()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { return false; }
    }

    /// Taskbar colour mode, for the tray icon.
    public static bool TaskbarDark()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return !(k?.GetValue("SystemUsesLightTheme") is int v && v == 1);
        }
        catch { return true; }
    }

    public static Pal Resolve(string id)
    {
        if (id == "system" || All.All(t => t.Id != id)) return WindowsAppsDark() ? WarmDark : Warm;
        return All.First(t => t.Id == id).Pal;
    }

    public static Pal Current => Resolve(Core.DataService.Instance.Settings.Theme);
}
