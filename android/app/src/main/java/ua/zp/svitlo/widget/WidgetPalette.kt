package ua.zp.svitlo.widget

import androidx.compose.ui.graphics.Color
import androidx.glance.color.ColorProvider as DayNight
import androidx.glance.unit.ColorProvider
import androidx.compose.ui.graphics.toArgb
import ua.zp.svitlo.ui.theme.Pal
import ua.zp.svitlo.ui.theme.ZapThemeId

enum class WidgetStyle { NONE, SCRIM, CARD }

fun styleOf(bgAlpha: Float) = when {
    bgAlpha <= 0.05f -> WidgetStyle.NONE
    bgAlpha < 0.6f -> WidgetStyle.SCRIM
    else -> WidgetStyle.CARD
}

/**
 * The widget's colours for the chosen [ZapThemeId].
 *  - NONE / SCRIM: white type straight on the wallpaper like Niagara's own clock, bars in the theme's
 *    dark-look accent; SCRIM adds a translucent backdrop in the theme's dark surface for busy wallpapers.
 *  - CARD: the theme's surface; light themes follow dark mode at draw time (day/night providers).
 */
class Palette(
    val bg: ColorProvider?,
    val text: ColorProvider,
    val dim: ColorProvider,
    val on: ColorProvider,
    val off: ColorProvider,
    val track: ColorProvider,
    val marker: ColorProvider,
    val chip: ColorProvider,
    val chipText: ColorProvider,
    /** Diagonal hatching over outage segments. */
    val hatch: ColorProvider,
    /** "Possible outage" segments. */
    val maybe: ColorProvider,
    /** Queue badge (scalloped cookie) and its number. */
    val badge: ColorProvider,
    val badgeText: ColorProvider,
    /** Countdown text colour (day, night) as ARGB for the RemoteViews chronometer; null = layout default (white). */
    val dimArgb: Pair<Int, Int>?,
) {
    companion object {
        fun from(style: WidgetStyle, theme: ZapThemeId): Palette {
            fun fixed(c: Color) = DayNight(day = c, night = c)
            fun dn(f: (Pal) -> Color) = DayNight(day = f(theme.day), night = f(theme.night))
            val white = Color.White
            val d = theme.night // on a wallpaper the theme's night look reads best
            return when (style) {
                WidgetStyle.NONE, WidgetStyle.SCRIM -> Palette(
                    bg = if (style == WidgetStyle.SCRIM) fixed(d.surface.copy(alpha = 0.45f)) else null,
                    text = fixed(white),
                    dim = fixed(white.copy(alpha = 0.85f)),
                    on = fixed(d.bar),
                    off = fixed(white.copy(alpha = 0.25f)),
                    track = fixed(white.copy(alpha = 0.25f)),
                    marker = fixed(white),
                    chip = fixed(white.copy(alpha = if (style == WidgetStyle.SCRIM) 0.20f else 0.22f)),
                    chipText = fixed(white),
                    hatch = fixed(white.copy(alpha = 0.35f)),
                    maybe = fixed(d.bar.copy(alpha = 0.45f)),
                    badge = fixed(d.bar),
                    badgeText = fixed(d.onPrimary),
                    dimArgb = null,
                )
                WidgetStyle.CARD -> Palette(
                    bg = dn { it.container },
                    text = dn { it.on },
                    dim = dn { it.onVariant },
                    on = dn { it.bar },
                    off = dn { it.highest },
                    track = dn { it.highest },
                    marker = dn { it.on },
                    chip = dn { it.ec },
                    chipText = dn { it.onEc },
                    hatch = dn { it.hatch },
                    maybe = dn { it.maybe },
                    badge = dn { it.pc },
                    badgeText = dn { it.onPc },
                    dimArgb = theme.day.onVariant.toArgb() to theme.night.onVariant.toArgb(),
                )
            }
        }
    }
}
