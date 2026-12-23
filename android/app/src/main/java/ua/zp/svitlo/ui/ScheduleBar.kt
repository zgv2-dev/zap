package ua.zp.svitlo.ui

import androidx.compose.animation.core.Animatable
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.layout.*
import androidx.compose.material3.ExperimentalMaterial3ExpressiveApi
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.RoundRect
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.graphics.drawscope.clipPath
import androidx.compose.ui.unit.dp
import kotlinx.coroutines.delay
import ua.zp.svitlo.data.DaySchedule
import ua.zp.svitlo.data.Power

/**
 * One day as separate segments (one per run of equal state), 3dp apart, 8dp inner corners and
 * fully rounded ends. Segments grow left to right on first show, [delayMs] + 50ms each.
 * [nowFraction] draws the "now" marker (today only).
 */
@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
fun DayBar(day: DaySchedule, nowFraction: Float?, cardColor: Color, delayMs: Long) {
    val cs = MaterialTheme.colorScheme
    val bars = ua.zp.svitlo.ui.theme.barColors()
    val runs = remember(day) { day.intervals() }
    val grow = remember(runs.size) { List(runs.size) { Animatable(0f) } }
    val spec = MaterialTheme.motionScheme.slowSpatialSpec<Float>()
    runs.indices.forEach { i ->
        LaunchedEffect(grow[i]) { delay(delayMs + i * 50L); grow[i].animateTo(1f, spec) }
    }
    val stick = if (nowFraction != null) 6.dp else 0.dp
    Canvas(Modifier.fillMaxWidth().height(44.dp + stick * 2)) {
        val top = stick.toPx(); val h = 44.dp.toPx(); val gap = 3.dp.toPx()
        val inner = 8.dp.toPx(); val outer = h / 2
        val total = size.width - gap * (runs.size - 1)
        var x = 0f
        runs.forEachIndexed { i, r ->
            val w = total * (r.toSlot - r.fromSlot) / day.slots.size
            val g = grow[i].value.coerceAtLeast(0f)
            val left = if (i == 0) outer else inner
            val right = if (i == runs.lastIndex) outer else inner
            val rect = RoundRect(x, top, x + w * g, top + h, CornerRadius(left), CornerRadius(right), CornerRadius(right), CornerRadius(left))
            segment(Path().apply { addRoundRect(rect) }, r.power, bars.on, bars.maybe, cs.surfaceContainerHighest, cs.outline)
            x += w + gap
        }
        nowFraction?.let { f ->
            val cx = f * size.width
            val ring = 3.dp.toPx(); val mw = 6.dp.toPx()
            drawRoundRect(cardColor, Offset(cx - mw / 2 - ring, 0f), Size(mw + ring * 2, size.height), CornerRadius(mw))
            drawRoundRect(cs.onSurface, Offset(cx - mw / 2, ring), Size(mw, size.height - ring * 2), CornerRadius(mw / 2))
        }
    }
}

private fun DrawScope.segment(path: Path, power: Power, on: Color, maybe: Color, track: Color, outline: Color) {
    when (power) {
        Power.ON -> drawPath(path, on)
        Power.MAYBE -> drawPath(path, maybe)
        Power.OFF -> {
            drawPath(path, track)
            // Diagonal hatching clipped to the segment.
            clipPath(path) {
                val step = 7.dp.toPx(); val b = path.getBounds()
                var x = b.left - b.height
                while (x < b.right) {
                    drawLine(outline.copy(alpha = 0.45f), Offset(x, b.bottom), Offset(x + b.height, b.top), 1.5.dp.toPx())
                    x += step
                }
            }
        }
    }
}
