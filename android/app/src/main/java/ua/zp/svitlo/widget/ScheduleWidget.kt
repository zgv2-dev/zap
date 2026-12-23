package ua.zp.svitlo.widget

import android.appwidget.AppWidgetManager
import android.content.Context
import android.os.Build
import android.util.Log
import android.util.SizeF
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.glance.text.FontWeight
import androidx.glance.text.TextStyle
import androidx.datastore.preferences.core.Preferences
import androidx.glance.*
import androidx.glance.action.actionStartActivity
import androidx.glance.action.clickable
import androidx.glance.appwidget.*
import androidx.glance.layout.*
import androidx.glance.state.PreferencesGlanceStateDefinition
import ua.zp.svitlo.data.*
import ua.zp.svitlo.ui.MainActivity
import java.time.ZonedDateTime

/**
 * Shows every saved address that fits, starting with the one chosen for this widget instance
 * (Settings.placeFor). Rows are packed to the top with fixed gaps.
 */
class ScheduleWidget : GlanceAppWidget() {
    override val sizeMode: SizeMode = SizeMode.Exact
    /** Holds only [REDRAW_TICK]; see [redrawAll]. */
    override val stateDefinition = PreferencesGlanceStateDefinition

    override suspend fun provideGlance(context: Context, id: GlanceId) {
        val initial = Prefs.get(context)
        val appWidgetId = GlanceAppWidgetManager(context).getAppWidgetId(id)
        provideContent {
            // Observe prefs: a running Glance session doesn't re-run provideGlance on updateAll.
            val settings by remember { Prefs.flow(context) }.collectAsState(initial)
            // Reading the tick makes every redrawAll() recompose with the current time.
            val tick = currentState<Preferences>()[REDRAW_TICK]
            val now = ZonedDateTime.now(KYIV)
            LaunchedEffect(settings.schedules, tick) {
                // One alarm for all widgets: the earliest switch among all saved queues.
                val t = ZonedDateTime.now(KYIV)
                scheduleRedrawAt(context, settings.schedules.values.mapNotNull { it.statusAt(t).changesAtEpochMs() }.minOrNull())
            }
            WidgetRoot(settings, settings.placeFor(appWidgetId), now)
        }
    }
}

/**
 * The root never carries the style: launchers re-apply RemoteViews onto the existing views, and a
 * background or corner clip that a later style no longer sets would stay (Без фону kept the dark
 * rounded backdrop). So the root is always transparent and unclipped, and the backdrop lives on an
 * inner Box that exists only in the Затемнення / Картка styles, so switching adds or removes it.
 */
/** The whole widget for [first] (then the other saved addresses); also rendered as the in-app preview. */
@Composable
fun WidgetRoot(settings: Settings, first: Place?, now: ZonedDateTime) {
    val style = styleOf(settings.bgAlpha)
    CompositionLocalProvider(LocalWidgetFont provides widgetFont(settings.widgetFont)) {
        Content(settings, listOfNotNull(first) + settings.places.filter { it != first }, Palette.from(style, ua.zp.svitlo.ui.theme.ZapThemeId.of(settings.theme)), style, now)
    }
}

@Composable
private fun Content(s: Settings, places: List<Place>, p: Palette, style: WidgetStyle, now: ZonedDateTime) {
    val root = GlanceModifier.fillMaxSize().appWidgetBackground()
        .background(androidx.glance.color.ColorProvider(day = Color.Transparent, night = Color.Transparent))
        .clickable(actionStartActivity<MainActivity>())
    val content = @Composable {
        if (places.isEmpty()) Message("Вкажіть адресу в застосунку Світлограф", p)
        else Blocks(s, places, p, style, now)
    }
    Box(root) {
        val bg = p.bg
        if (bg == null) {
            // Wallpaper style: flush like Niagara rows. A Column, not a Box, so it inflates as a different
            // view than the backdrop Box below (launchers that patch a reused view would keep its background);
            // background and corners are still reset explicitly for launchers that reuse it anyway.
            Column(
                GlanceModifier.fillMaxSize()
                    .background(androidx.glance.color.ColorProvider(day = Color.Transparent, night = Color.Transparent))
                    .cornerRadius(0.dp)
                    .padding(vertical = 6.dp),
            ) { content() }
        } else {
            val card = GlanceModifier.fillMaxSize().background(bg)
                .let { if (Build.VERSION.SDK_INT >= 31) it.cornerRadius(android.R.dimen.system_app_widget_background_radius) else it.cornerRadius(28.dp) }
            // Inner padding ≥ 0.3 × the corner radius, so the rounded corners never touch text or chips.
            Box(card.padding(16.dp)) { content() }
        }
    }
}

// Row heights in dp: headline + until-line, bar image, outage chips.
private const val HEADER = 64
private const val HEADER_COMPACT = 78
private const val GAP = 4
private const val BLOCK_GAP = 10
private const val CHIPS = 34

/**
 * As many address blocks (header + rolling bar) as fit the height, then outage chips if room is
 * left. The bar is one rolling 24 h window with "now" in the middle, so it already covers tomorrow.
 * Spare height first grows the bars (20 → 28dp), the rest is shared evenly between the blocks by
 * weighted spacers, so the first block sits at the top and the last at the bottom.
 * Height unknown → everything (max 4 addresses), still spread by the spacers.
 */
@Composable
private fun Blocks(s: Settings, places: List<Place>, p: Palette, style: WidgetStyle, now: ZonedDateTime) {
    // Lock-screen sizes (LockStar puts widgets in a short row near the clock): one address, header only.
    val size = LocalSize.current
    if (size.height.value in 1f..71f || size.width.value in 1f..169f) {
        val schedule = s.schedules[places.first().queue]
        if (schedule == null) Message("Завантаження…", p)
        else Box(GlanceModifier.fillMaxSize(), contentAlignment = Alignment.CenterStart) {
            Header(schedule.statusAt(now), schedule.queue, null, now, p, style, tiny = true, badge = size.width.value >= 150f)
        }
        return
    }
    val avail = widgetHeightDp() - (if (p.bg != null) 32 else 12) // vertical padding of the style
    val known = avail > 0
    val multi = places.size > 1
    val head = if (multi) HEADER_COMPACT else HEADER
    val block = head + GAP + BAR_IMAGE_DP
    val n = if (!known) minOf(places.size, 4) else ((avail + BLOCK_GAP) / (block + BLOCK_GAP)).coerceIn(1, minOf(places.size, 4))
    var spare = if (known) avail - n * block - (n - 1) * BLOCK_GAP else Int.MAX_VALUE
    val showBar = !known || avail >= block
    val chips = (spare >= GAP + CHIPS).also { if (it) spare -= GAP + CHIPS }
    // Leftover height grows the bars up to 28dp before it becomes spacing.
    val barDp = if (!known || !showBar) BAR_DP else BAR_DP + minOf(BAR_MAX_DP - BAR_DP, spare / 2 / n)

    val today = now.toLocalDate()
    Column(GlanceModifier.fillMaxSize()) {
        var first = true
        // Equal free space between blocks; none above the first or below the last.
        @Composable fun gap() { if (!first) Spacer(GlanceModifier.defaultWeight()); first = false }
        places.take(n).forEach { place ->
            gap()
            val schedule = s.schedules[place.queue]
            if (schedule == null) {
                // Not Message(): that fills the whole widget.
                FText("${place.shortLabel}: завантаження графіка…", maxLines = 1,
                    style = TextStyle(color = p.text, fontSize = 14.sp, fontWeight = FontWeight.Medium))
                return@forEach
            }
            Header(schedule.statusAt(now), schedule.queue, place.shortLabel.takeIf { multi }, now, p, style, compact = multi)
            if (!showBar) return@forEach
            // Single address: the bar is a block of its own; stacked addresses keep header and bar together.
            if (multi) Spacer(GlanceModifier.height(GAP.dp)) else gap()
            RollingBar(schedule, now, p, barDp)
        }
        val firstDay = s.schedules[places.first().queue]?.day(today)
        if (chips && firstDay != null) {
            gap()
            val upcoming = firstDay.intervals().filter { it.power != Power.ON && it.toSlot * 30 > now.hour * 60 + now.minute }
            OffChips(if (upcoming.isEmpty()) "Сьогодні більше без відключень" else "Без світла", upcoming, p)
        }
    }
}

/** The widget's current height in dp (Exact size mode), else the largest the launcher reports; 0 = unknown. */
@Composable
private fun widgetHeightDp(): Int = LocalSize.current.height.value.toInt().takeIf { it > 0 } ?: reportedHeightDp()

/** Largest height the launcher reports, in dp; 0 = unknown → full layout. */
@Composable
private fun reportedHeightDp(): Int {
    val opts = LocalAppWidgetOptions.current
    val sizes: List<SizeF> = when {
        Build.VERSION.SDK_INT >= 33 -> opts.getParcelableArrayList(AppWidgetManager.OPTION_APPWIDGET_SIZES, SizeF::class.java)
        Build.VERSION.SDK_INT >= 31 -> @Suppress("DEPRECATION") opts.getParcelableArrayList(AppWidgetManager.OPTION_APPWIDGET_SIZES)
        else -> null
    }.orEmpty()
    val max = opts.getInt(AppWidgetManager.OPTION_APPWIDGET_MAX_HEIGHT, 0)
    val h = maxOf(max, sizes.maxOfOrNull { it.height.toInt() } ?: 0)
    Log.d("SvitloWidget", "LocalSize=${LocalSize.current} maxHeight=$max sizes=$sizes → h=$h")
    return h
}
