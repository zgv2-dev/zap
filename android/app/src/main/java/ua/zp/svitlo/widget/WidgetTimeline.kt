package ua.zp.svitlo.widget

import android.graphics.Bitmap
import android.graphics.Canvas
import android.graphics.Paint
import android.graphics.Path
import android.graphics.PorterDuff
import android.graphics.PorterDuffXfermode
import android.graphics.RectF
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.toArgb
import androidx.compose.ui.unit.dp
import androidx.glance.*
import androidx.glance.layout.*
import androidx.glance.unit.ColorProvider
import ua.zp.svitlo.data.*
import java.time.ZonedDateTime

/** Bar 20dp tall (up to 28dp on tall widgets); the image adds 4dp above and below for the "now" marker. */
const val BAR_DP = 20
const val BAR_MAX_DP = 28
private const val STICK_DP = 4
const val BAR_IMAGE_DP = BAR_DP + 2 * STICK_DP

/** One piece of the day bar, in minutes from midnight; [power] null = no schedule published yet. */
private class Run(val from: Int, val to: Int, val power: Power?)

/** Today 00–24, cut into runs of equal state; nothing published yet = one empty run. */
private fun runs(schedule: Schedule, now: ZonedDateTime): List<Run> =
    schedule.day(now.toLocalDate())?.intervals()?.map { Run(it.fromSlot * 30, it.toSlot * 30, it.power) }
        ?: listOf(Run(0, WINDOW_MIN, null))

private const val WINDOW_MIN = 24 * 60

/**
 * The day bar: today 00–24 as separate rounded segments (2dp gaps, 4dp inner corners, round ends)
 * drawn as alpha masks at the widget's real pixel width and tinted at render time. The bar stays
 * still and the "now" marker moves along it. Unpublished hours are the bare track.
 */
@Composable
fun RollingBar(schedule: Schedule, now: ZonedDateTime, p: Palette, barDp: Int = BAR_DP) {
    val ctx = LocalContext.current
    val d = ctx.resources.displayMetrics.density
    val w = ((LocalSize.current.width.value.takeIf { it > 0f } ?: 300f) * d).toInt().coerceIn(200, 1400)
    val imageDp = barDp + 2 * STICK_DP
    val h = (imageDp * d).toInt()
    val runs = runs(schedule, now)
    val paths = segmentPaths(runs, w, d, barDp)
    val markerX = (w * (now.hour * 60 + now.minute) / WINDOW_MIN.toFloat()).coerceIn(2 * d, w - 2 * d)
    fun layer(vararg powers: Power?, hatch: Boolean = false) = mask(w, h) { c, paint ->
        val shapes = Path().apply { runs.forEachIndexed { i, r -> if (r.power in powers) addPath(paths[i]) } }
        if (!hatch) c.drawPath(shapes, paint)
        else {
            // Diagonal stripes, clipped to the outage segments.
            c.save(); c.clipPath(shapes)
            paint.strokeWidth = 1.5f * d
            var x = -h.toFloat(); while (x < w) { c.drawLine(x, h.toFloat(), x + h, 0f, paint); x += 6 * d }
            c.restore()
        }
        // Clear a gap around the marker.
        paint.xfermode = PorterDuffXfermode(PorterDuff.Mode.CLEAR)
        c.drawRect(markerX - 4 * d, 0f, markerX + 4 * d, h.toFloat(), paint)
        paint.xfermode = null
    }
    Box(GlanceModifier.fillMaxWidth().height(imageDp.dp)) {
        Layer(layer(Power.ON), p.on)
        Layer(layer(Power.OFF, Power.MAYBE, null), p.track)
        Layer(layer(Power.MAYBE), p.maybe)
        Layer(layer(Power.OFF, hatch = true), p.hatch)
        Layer(mask(w, h) { c, paint -> c.drawRoundRect(RectF(markerX - 2 * d, 0f, markerX + 2 * d, h.toFloat()), 2 * d, 2 * d, paint) }, p.marker)
    }
}

private fun segmentPaths(runs: List<Run>, w: Int, d: Float, barDp: Int): List<Path> {
    val gap = 2 * d; val top = STICK_DP * d; val bottom = top + barDp * d
    val outer = barDp * d / 2; val inner = 4 * d
    val total = w - gap * (runs.size - 1)
    var x = 0f
    return runs.mapIndexed { i, r ->
        val sw = total * (r.to - r.from) / WINDOW_MIN
        val l = if (i == 0) outer else inner
        val rr = if (i == runs.lastIndex) outer else inner
        Path().apply {
            addRoundRect(RectF(x, top, x + sw, bottom), floatArrayOf(l, l, rr, rr, rr, rr, l, l), Path.Direction.CW)
        }.also { x += sw + gap }
    }
}

private fun mask(w: Int, h: Int, draw: (Canvas, Paint) -> Unit): Bitmap =
    Bitmap.createBitmap(w, h, Bitmap.Config.ALPHA_8).also { draw(Canvas(it), Paint(Paint.ANTI_ALIAS_FLAG)) }

/**
 * An alpha mask in [color]. Opaque colours tint at draw time (resource colours follow dark mode);
 * translucent ones are baked into the bitmap, because launchers drop the alpha of an ImageView tint
 * and draw e.g. white 25% as dark grey.
 */
@Composable
fun Layer(bmp: Bitmap, color: ColorProvider) {
    val argb = color.getColor(LocalContext.current).toArgb()
    if (android.graphics.Color.alpha(argb) == 255) {
        Image(ImageProvider(bmp), null, GlanceModifier.fillMaxSize(), contentScale = ContentScale.FillBounds, colorFilter = ColorFilter.tint(color))
        return
    }
    val baked = Bitmap.createBitmap(bmp.width, bmp.height, Bitmap.Config.ARGB_8888)
    Canvas(baked).drawBitmap(bmp, 0f, 0f, Paint().apply { this.color = argb })
    Image(ImageProvider(baked), null, GlanceModifier.fillMaxSize(), contentScale = ContentScale.FillBounds)
}
