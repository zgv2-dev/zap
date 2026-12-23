package ua.zp.svitlo.ui

import androidx.compose.animation.core.Animatable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.unit.dp
import kotlinx.coroutines.delay
import ua.zp.svitlo.data.KYIV
import java.time.LocalDateTime
import java.time.ZonedDateTime
import java.time.format.DateTimeFormatter
import java.util.Locale

val UK: Locale = Locale.forLanguageTag("uk")

/** Opening motion: the block rises ~60dp and fades in, [index] × 70ms after the screen appears. */
@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
fun Modifier.riseIn(index: Int): Modifier {
    val p = remember { Animatable(0f) }
    val spec = MaterialTheme.motionScheme.slowSpatialSpec<Float>()
    LaunchedEffect(Unit) { delay(index * 70L); p.animateTo(1f, spec) }
    return graphicsLayer {
        translationY = (1f - p.value) * 60.dp.toPx()
        alpha = p.value.coerceIn(0f, 1f)
    }
}

/** A section card: 28dp corners on surfaceContainer, 20dp padding. */
@Composable
fun Section(modifier: Modifier = Modifier, content: @Composable ColumnScope.() -> Unit) =
    Surface(modifier.fillMaxWidth(), shape = RoundedCornerShape(28.dp), color = MaterialTheme.colorScheme.surfaceContainer) {
        Column(Modifier.padding(20.dp), verticalArrangement = Arrangement.spacedBy(12.dp), content = content)
    }

/** Small uppercase section label ("ГРАФІК", "АДРЕСА"…). */
@Composable
fun SectionLabel(text: String, modifier: Modifier = Modifier) = Text(
    text.uppercase(UK), modifier = modifier,
    style = MaterialTheme.typography.labelMedium,
    color = MaterialTheme.colorScheme.onSurfaceVariant,
)

/** Current Kyiv time, ticking on each wall-clock second. */
@Composable
fun rememberNow(): ZonedDateTime {
    val now by produceState(ZonedDateTime.now(KYIV)) {
        while (true) {
            delay(1000 - System.currentTimeMillis() % 1000)
            value = ZonedDateTime.now(KYIV)
        }
    }
    return now
}

private val HM = DateTimeFormatter.ofPattern("HH:mm")
fun hm(t: LocalDateTime) = t.format(HM)

/** "3,5 год" / "3 год" for a run of half-hour slots. */
fun hoursText(slots: Int) = if (slots % 2 == 0) "${slots / 2} год" else "${slots / 2},5 год"

/** "3 год 23 хв" / "45 хв" / "1 хв". */
fun durationText(minutes: Long): String {
    val h = minutes / 60; val m = minutes % 60
    return when { h == 0L -> "${maxOf(m, 1)} хв"; m == 0L -> "$h год"; else -> "$h год $m хв" }
}
