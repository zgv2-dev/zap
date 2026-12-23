package ua.zp.svitlo.widget

import android.graphics.Bitmap
import android.graphics.Canvas
import android.graphics.Matrix
import android.graphics.Paint
import androidx.compose.material3.MaterialShapes
import androidx.compose.runtime.Composable
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.glance.*
import androidx.glance.appwidget.AndroidRemoteViews
import androidx.glance.appwidget.cornerRadius
import androidx.glance.layout.*
import androidx.glance.text.FontWeight
import androidx.glance.text.TextAlign
import androidx.glance.text.TextStyle
import androidx.graphics.shapes.toPath
import ua.zp.svitlo.data.*
import java.time.ZonedDateTime

@Composable
fun Message(text: String, p: Palette) =
    Box(GlanceModifier.fillMaxSize(), contentAlignment = Alignment.CenterStart) {
        FText(text, style = TextStyle(color = p.text, fontSize = 16.sp, fontWeight = FontWeight.Bold))
    }

/**
 * State + "до 18:00 · ще 3:22:41" on the left, the queue in a scalloped cookie on the right.
 * [compact]: stacked addresses. [tiny]: lock-screen sizes (LockStar), smaller text, badge only if [badge].
 */
@Composable
fun Header(
    status: NowStatus, queue: String, place: String?, now: ZonedDateTime, p: Palette, style: WidgetStyle,
    compact: Boolean = false, tiny: Boolean = false, badge: Boolean = true,
) {
    val ctx = LocalContext.current
    val label = when (status.power) {
        Power.ON -> "Світло є"
        Power.OFF -> "Світла немає"
        Power.MAYBE -> "Можливе відключення"
        null -> "Немає графіка на сьогодні"
    }
    val badgeDp = if (tiny) 40 else if (compact) 46 else 58
    val title = if (tiny) 20.sp else if (compact) 24.sp else 34.sp
    Row(GlanceModifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
        Column(GlanceModifier.defaultWeight()) {
            FText(label, maxLines = 1, style = TextStyle(color = p.text, fontSize = title, fontWeight = FontWeight.Bold))
            UntilLine(status, now, p, style)
            // Several saved addresses: say which one this block shows.
            place?.let { FText(it, maxLines = 1, style = TextStyle(color = p.dim, fontSize = 11.sp, fontWeight = FontWeight.Medium)) }
        }
        if (!badge) return@Row
        Spacer(GlanceModifier.width(8.dp))
        Box(GlanceModifier.size(badgeDp.dp), contentAlignment = Alignment.Center) {
            Image(ImageProvider(cookie(ctx.resources.displayMetrics.density, badgeDp)), null, GlanceModifier.fillMaxSize(),
                colorFilter = ColorFilter.tint(p.badge))
            FText(queue, maxLines = 1, style = TextStyle(color = p.badgeText, fontSize = if (tiny || compact) 16.sp else 20.sp, fontWeight = FontWeight.Bold, textAlign = TextAlign.Center))
        }
    }
}

/** Until-text plus the live countdown, which ticks on the launcher side. Countdown only for a future switch. */
@Composable
private fun UntilLine(status: NowStatus, now: ZonedDateTime, p: Palette, style: WidgetStyle) {
    val ctx = LocalContext.current
    val until = status.shortUntil(now.toLocalDateTime()) ?: return
    val target = status.changesAtEpochMs()?.takeIf { it > System.currentTimeMillis() }
    val dim = TextStyle(color = p.dim, fontSize = 14.sp, fontWeight = FontWeight.Medium)
    if (target == null) { FText(until, maxLines = 1, style = dim); return }
    Row(verticalAlignment = Alignment.CenterVertically) {
        FText("$until · ще ", maxLines = 1, style = dim)
        AndroidRemoteViews(countdownViews(ctx, target, p.dimArgb, LocalWidgetFont.current))
    }
}

/** Material's 9-sided cookie as an alpha mask, tinted by the palette. */
private fun cookie(density: Float, sizeDp: Int): Bitmap {
    val px = (sizeDp * density).toInt()
    val path = MaterialShapes.Cookie9Sided.toPath().apply { transform(Matrix().apply { setScale(px.toFloat(), px.toFloat()) }) }
    return Bitmap.createBitmap(px, px, Bitmap.Config.ALPHA_8).also { Canvas(it).drawPath(path, Paint(Paint.ANTI_ALIAS_FLAG)) }
}

@Composable
fun OffChips(title: String, off: List<Interval>, p: Palette) = Row(GlanceModifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
    FText(title, maxLines = 1, style = TextStyle(color = p.dim, fontSize = 12.sp, fontWeight = FontWeight.Bold))
    off.take(3).forEach { iv ->
        Spacer(GlanceModifier.width(6.dp))
        Box(GlanceModifier.background(p.chip).cornerRadius(12.dp).padding(horizontal = 10.dp, vertical = 4.dp)) {
            FText("${iv.from}–${iv.to}", maxLines = 1, style = TextStyle(color = p.chipText, fontSize = 13.sp, fontWeight = FontWeight.Bold))
        }
    }
}
