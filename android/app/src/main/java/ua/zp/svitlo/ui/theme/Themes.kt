package ua.zp.svitlo.ui.theme

import androidx.compose.material3.ColorScheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.staticCompositionLocalOf
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.lerp

/**
 * One look of a ZAP theme: the handful of colours the renders were drawn with
 * (theme-renders/themes-source.html). The app's M3 scheme and the widget palette are both derived from it.
 */
class Pal(
    val dark: Boolean,
    primary: Long, onPrimary: Long, pc: Long, onPc: Long, sc: Long, onSc: Long,
    surface: Long, container: Long, high: Long, highest: Long, on: Long, onVariant: Long, outline: Long,
    ec: Long, onEc: Long, bar: Long, maybe: Long, z: Long, wall: List<Long>,
) {
    val primary = Color(primary); val onPrimary = Color(onPrimary)
    val pc = Color(pc); val onPc = Color(onPc); val sc = Color(sc); val onSc = Color(onSc)
    val surface = Color(surface); val container = Color(container); val high = Color(high); val highest = Color(highest)
    val on = Color(on); val onVariant = Color(onVariant); val outline = Color(outline)
    val ec = Color(ec); val onEc = Color(onEc)
    /** Schedule "power on", "possible outage", the wordmark's bolt Z. */
    val bar = Color(bar); val maybe = Color(maybe); val z = Color(z)
    /** Wallpaper stand-in behind the in-app widget preview (160° gradient). */
    val wall = wall.map(::Color)
    /** Diagonal hatching over outage segments: outline at ~45% over the track. */
    val hatch get() = lerp(highest, outline, 0.45f)

    fun scheme(): ColorScheme {
        val low = lerp(surface, container, 0.5f)
        return if (dark) darkColorScheme(
            primary = primary, onPrimary = onPrimary, primaryContainer = pc, onPrimaryContainer = onPc,
            secondary = primary, onSecondary = onPrimary, secondaryContainer = sc, onSecondaryContainer = onSc,
            tertiary = bar, onTertiary = onPrimary, tertiaryContainer = sc, onTertiaryContainer = onSc,
            error = onEc, onError = ec, errorContainer = ec, onErrorContainer = onEc,
            background = surface, onBackground = on, surface = surface, onSurface = on,
            surfaceVariant = highest, onSurfaceVariant = onVariant, outline = outline, outlineVariant = highest,
            surfaceContainerLowest = surface, surfaceContainerLow = low, surfaceContainer = container,
            surfaceContainerHigh = high, surfaceContainerHighest = highest,
        ) else lightColorScheme(
            primary = primary, onPrimary = onPrimary, primaryContainer = pc, onPrimaryContainer = onPc,
            secondary = primary, onSecondary = onPrimary, secondaryContainer = sc, onSecondaryContainer = onSc,
            tertiary = primary, onTertiary = onPrimary, tertiaryContainer = sc, onTertiaryContainer = onSc,
            error = onEc, onError = ec, errorContainer = ec, onErrorContainer = onEc,
            background = surface, onBackground = on, surface = surface, onSurface = on,
            surfaceVariant = highest, onSurfaceVariant = onVariant, outline = outline, outlineVariant = highest,
            surfaceContainerLowest = Color.White, surfaceContainerLow = low, surfaceContainer = container,
            surfaceContainerHigh = high, surfaceContainerHighest = highest,
        )
    }
}

// Warm pastel = ZAP's original palette (kept exactly; Theme.kt also keeps its hand-tuned M3 schemes).
internal val WarmPal = Pal(dark = false,
    primary = 0xFFEE9A62, onPrimary = 0xFF3A1A05, pc = 0xFFFFD9BE, onPc = 0xFF4A2208, sc = 0xFFFCE7A8, onSc = 0xFF3E2E00,
    surface = 0xFFFFF7F0, container = 0xFFFBEDE1, high = 0xFFF6E4D5, highest = 0xFFF0DCCB, on = 0xFF3A2A20, onVariant = 0xFF6E5A4D, outline = 0xFFB8A291,
    ec = 0xFFF9D2D2, onEc = 0xFF4A1418, bar = 0xFFF4A06B, maybe = 0xFFF7CFA6, z = 0xFFF2B544, wall = listOf(0xFFF9C9A6, 0xFFF3B7B0, 0xFFE7C9E4))
internal val WarmDarkPal = Pal(dark = true,
    primary = 0xFFFFB98C, onPrimary = 0xFF4A2208, pc = 0xFF6B3B1E, onPc = 0xFFFFE3D0, sc = 0xFF5A4710, onSc = 0xFFFCE7A8,
    surface = 0xFF1E1714, container = 0xFF2A211C, high = 0xFF352A24, highest = 0xFF40332B, on = 0xFFF3E6DC, onVariant = 0xFFD3C1B4, outline = 0xFF9C887A,
    ec = 0xFF6E2A2E, onEc = 0xFFFFD9DA, bar = 0xFFFFB98C, maybe = 0xFF8A5A3C, z = 0xFFFFD27A, wall = listOf(0xFF5B3A2E, 0xFF3B2730, 0xFF211A22))
private val PinkPal = Pal(dark = false,
    primary = 0xFFE5679B, onPrimary = 0xFFFFFFFF, pc = 0xFFFFD6E5, onPc = 0xFF5A1030, sc = 0xFFF9D9F0, onSc = 0xFF4A1840,
    surface = 0xFFFFF5F8, container = 0xFFFCEAF1, high = 0xFFF7DDE8, highest = 0xFFF1D0DE, on = 0xFF3B1F2A, onVariant = 0xFF7C5A68, outline = 0xFFBB95A5,
    ec = 0xFFE9D3F5, onEc = 0xFF3D1458, bar = 0xFFF07AAE, maybe = 0xFFF8C3DA, z = 0xFFF06FA6, wall = listOf(0xFFF9B7D0, 0xFFF3C6E6, 0xFFD9C9F5))
private val PinkDarkPal = Pal(dark = true,
    primary = 0xFFFFA6C9, onPrimary = 0xFF5A1030, pc = 0xFF6E2848, onPc = 0xFFFFD9E7, sc = 0xFF5A2D57, onSc = 0xFFF9D9F0,
    surface = 0xFF1F1418, container = 0xFF2B1C22, high = 0xFF36242C, highest = 0xFF422D37, on = 0xFFF7E3EB, onVariant = 0xFFD5B9C5, outline = 0xFFA0828F,
    ec = 0xFF5B2A6E, onEc = 0xFFF0D7FF, bar = 0xFFFFA6C9, maybe = 0xFF7A4058, z = 0xFFFF8FBE, wall = listOf(0xFF5A2440, 0xFF3A1E3A, 0xFF1E1424))
private val RedBlackPal = Pal(dark = true,
    primary = 0xFFE5262E, onPrimary = 0xFFFFFFFF, pc = 0xFF3A0E10, onPc = 0xFFFFD9D9, sc = 0xFF2E1A1B, onSc = 0xFFFFB3B3,
    surface = 0xFF0B0B0C, container = 0xFF161416, high = 0xFF211C1E, highest = 0xFF2C2427, on = 0xFFF5F1F1, onVariant = 0xFFB8A9AC, outline = 0xFF6E5E62,
    ec = 0xFF2A2A2C, onEc = 0xFFFF5A5F, bar = 0xFFE5262E, maybe = 0xFF6A1A1E, z = 0xFFFF2D36, wall = listOf(0xFF5A0A0E, 0xFF0B0B0C, 0xFF0B0B0C))
private val BlueYellowPal = Pal(dark = false,
    primary = 0xFF0057B7, onPrimary = 0xFFFFFFFF, pc = 0xFFFFD500, onPc = 0xFF2A2200, sc = 0xFFFFE873, onSc = 0xFF2A2200,
    surface = 0xFFF5F8FF, container = 0xFFE8EEFB, high = 0xFFDCE5F7, highest = 0xFFCFDBF2, on = 0xFF0E1F3D, onVariant = 0xFF4D5F80, outline = 0xFF8A9BBA,
    ec = 0xFF0E2F66, onEc = 0xFFFFE873, bar = 0xFFFFC800, maybe = 0xFFFFE58A, z = 0xFFFFC300, wall = listOf(0xFF5B9BEA, 0xFFFFE16B, 0xFFFFD43A))
private val BlueYellowDarkPal = Pal(dark = true,
    primary = 0xFFFFD500, onPrimary = 0xFF1A1600, pc = 0xFF0057B7, onPc = 0xFFFFF3B0, sc = 0xFF2B4A80, onSc = 0xFFFFE873,
    surface = 0xFF0A1628, container = 0xFF11213A, high = 0xFF1A2D4B, highest = 0xFF23395C, on = 0xFFEAF1FF, onVariant = 0xFFA9BBDA, outline = 0xFF5F769C,
    ec = 0xFF3D3410, onEc = 0xFFFFE873, bar = 0xFFFFD500, maybe = 0xFF6B5E1F, z = 0xFFFFD500, wall = listOf(0xFF0B2A55, 0xFF0A1628, 0xFF3D3410))
private val NeonPal = Pal(dark = true,
    primary = 0xFF39FF6A, onPrimary = 0xFF001A08, pc = 0xFF0F3A1C, onPc = 0xFF7DFF9F, sc = 0xFF12301D, onSc = 0xFF39FF6A,
    surface = 0xFF070A08, container = 0xFF0E1410, high = 0xFF152019, highest = 0xFF1C2B21, on = 0xFFD8FFE4, onVariant = 0xFF7FB592, outline = 0xFF2F5A3E,
    ec = 0xFF3A0A2A, onEc = 0xFFFF4FD8, bar = 0xFF39FF6A, maybe = 0xFF1C6B33, z = 0xFF39FF6A, wall = listOf(0xFF0B1F12, 0xFF05080A, 0xFF2A0A26))
private val DustPal = Pal(dark = true,
    primary = 0xFFFF9E1F, onPrimary = 0xFF2A1500, pc = 0xFF5A3608, onPc = 0xFFFFD08A, sc = 0xFF4A3510, onSc = 0xFFFFC266,
    surface = 0xFF1A1206, container = 0xFF261A0A, high = 0xFF33230E, highest = 0xFF403013, on = 0xFFFFE9C2, onVariant = 0xFFC9A870, outline = 0xFF7A5D2E,
    ec = 0xFF0F3B44, onEc = 0xFF7FE3F0, bar = 0xFFFFB347, maybe = 0xFF7A5222, z = 0xFFFFB020, wall = listOf(0xFFE08A2A, 0xFFA8561A, 0xFF3A2008))
private val AmoledPal = Pal(dark = true,
    primary = 0xFFFFFFFF, onPrimary = 0xFF000000, pc = 0xFF262626, onPc = 0xFFFFFFFF, sc = 0xFF333333, onSc = 0xFFFFFFFF,
    surface = 0xFF000000, container = 0xFF0D0D0D, high = 0xFF1A1A1A, highest = 0xFF262626, on = 0xFFFFFFFF, onVariant = 0xFFA3A3A3, outline = 0xFF555555,
    ec = 0xFF2A2A2A, onEc = 0xFFFFFFFF, bar = 0xFFFFFFFF, maybe = 0xFF5A5A5A, z = 0xFFFFFFFF, wall = listOf(0xFF000000, 0xFF000000, 0xFF000000))
private val MintPal = Pal(dark = false,
    primary = 0xFF2FA57A, onPrimary = 0xFFFFFFFF, pc = 0xFFBFEBD8, onPc = 0xFF0A3324, sc = 0xFFD9F0C6, onSc = 0xFF1E3310,
    surface = 0xFFF3FBF7, container = 0xFFE4F4EC, high = 0xFFD6EDE2, highest = 0xFFC8E5D7, on = 0xFF10291F, onVariant = 0xFF4A6B5D, outline = 0xFF8DB3A2,
    ec = 0xFFFFD9CC, onEc = 0xFF4A1A0A, bar = 0xFF4CC594, maybe = 0xFFB5E6CF, z = 0xFF2FA57A, wall = listOf(0xFFA8E6CC, 0xFFCDEFD9, 0xFFF3E9B5))

/**
 * A theme the user picks in "Тема". Light themes switch to their [night] twin with the phone's dark mode;
 * the moody ones are always dark. [alias] is the launcher activity-alias carrying the matching icon.
 */
enum class ZapThemeId(val id: String, val label: String, val day: Pal, val night: Pal, val alias: String) {
    WARM("warm", "Тепла пастель", WarmPal, WarmDarkPal, "IconWarm"),
    PINK("pink", "Рожева", PinkPal, PinkDarkPal, "IconPink"),
    RED_BLACK("redblack", "Червоно-чорна", RedBlackPal, RedBlackPal, "IconRedBlack"),
    BLUE_YELLOW("bluey", "Синьо-жовта", BlueYellowPal, BlueYellowDarkPal, "IconBlueYellow"),
    NEON_2077("neon", "Неон 2077", NeonPal, NeonPal, "IconNeon"),
    DUST_2049("br2049", "Пустка 2049", DustPal, DustPal, "IconDust"),
    AMOLED("amoled", "Чорна AMOLED", AmoledPal, AmoledPal, "IconAmoled"),
    MINT("mint", "Мʼята", MintPal, MintPal, "IconMint");

    fun pal(systemDark: Boolean) = if (systemDark) night else day
    /** Always the same look regardless of the phone's dark mode. */
    val fixed get() = day === night

    companion object {
        fun of(id: String?) = entries.firstOrNull { it.id == id } ?: WARM
    }
}

val LocalPal = staticCompositionLocalOf { WarmPal }
