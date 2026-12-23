package ua.zp.svitlo.ui.theme

import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.ReadOnlyComposable
import androidx.compose.ui.graphics.Color

// ZAP's warm pastel palette, fixed (not taken from the wallpaper). The widget's card style uses the same values (res/values*/colors.xml).
private val WarmLight = lightColorScheme(
    primary = Color(0xFFEE9A62), onPrimary = Color(0xFF3A1A05), primaryContainer = Color(0xFFFFD9BE), onPrimaryContainer = Color(0xFF4A2208),
    secondary = Color(0xFF8A6A10), onSecondary = Color.White, secondaryContainer = Color(0xFFFCE7A8), onSecondaryContainer = Color(0xFF3E2E00),
    tertiary = Color(0xFF4F6B44), onTertiary = Color.White, tertiaryContainer = Color(0xFFD6E8C9), onTertiaryContainer = Color(0xFF1F3317),
    error = Color(0xFFC25058), onError = Color.White, errorContainer = Color(0xFFF9D2D2), onErrorContainer = Color(0xFF4A1418),
    background = Color(0xFFFFF7F0), onBackground = Color(0xFF3A2A20), surface = Color(0xFFFFF7F0), onSurface = Color(0xFF3A2A20),
    surfaceVariant = Color(0xFFF0DCCB), onSurfaceVariant = Color(0xFF7A6557), outline = Color(0xFFB8A291), outlineVariant = Color(0xFFE6D3C3),
    surfaceContainerLowest = Color(0xFFFFFFFF), surfaceContainerLow = Color(0xFFFDF2E8), surfaceContainer = Color(0xFFFBEDE1),
    surfaceContainerHigh = Color(0xFFF6E4D5), surfaceContainerHighest = Color(0xFFF0DCCB),
)
private val WarmDark = darkColorScheme(
    primary = Color(0xFFFFB98C), onPrimary = Color(0xFF4A2208), primaryContainer = Color(0xFF6B3B1E), onPrimaryContainer = Color(0xFFFFE3D0),
    secondary = Color(0xFFE9CF7A), onSecondary = Color(0xFF3E2E00), secondaryContainer = Color(0xFF5A4710), onSecondaryContainer = Color(0xFFFCE7A8),
    tertiary = Color(0xFFB9D2AC), onTertiary = Color(0xFF1F3317), tertiaryContainer = Color(0xFF3A4F33), onTertiaryContainer = Color(0xFFD6E8C9),
    error = Color(0xFFFFB3B5), onError = Color(0xFF4A1418), errorContainer = Color(0xFF6E2A2E), onErrorContainer = Color(0xFFFFD9DA),
    background = Color(0xFF1E1714), onBackground = Color(0xFFF3E6DC), surface = Color(0xFF1E1714), onSurface = Color(0xFFF3E6DC),
    surfaceVariant = Color(0xFF40332B), onSurfaceVariant = Color(0xFFD3C1B4), outline = Color(0xFF9C887A), outlineVariant = Color(0xFF4A3B32),
    surfaceContainerLowest = Color(0xFF18120F), surfaceContainerLow = Color(0xFF241C18), surfaceContainer = Color(0xFF2A211C),
    surfaceContainerHigh = Color(0xFF352A24), surfaceContainerHighest = Color(0xFF40332B),
)

/** Schedule bar colours that aren't plain scheme roles; from the current theme. */
class BarColors(val on: Color, val maybe: Color)
@Composable @ReadOnlyComposable
fun barColors() = LocalPal.current.let { BarColors(it.bar, it.maybe) }

@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
fun ZapTheme(theme: ZapThemeId = ZapThemeId.WARM, content: @Composable () -> Unit) {
    val dark = isSystemInDarkTheme()
    val pal = theme.pal(dark)
    // Warm pastel keeps its hand-tuned M3 schemes; the others are derived from their palette.
    val scheme = if (theme == ZapThemeId.WARM) (if (dark) WarmDark else WarmLight) else pal.scheme()
    CompositionLocalProvider(LocalPal provides pal) {
        MaterialExpressiveTheme(colorScheme = scheme, motionScheme = MotionScheme.expressive(), typography = zapTypography(), content = content)
    }
}
