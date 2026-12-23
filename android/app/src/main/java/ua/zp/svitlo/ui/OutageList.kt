package ua.zp.svitlo.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Bolt
import androidx.compose.material.icons.filled.PowerOff
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.alpha
import androidx.compose.ui.draw.clip
import androidx.compose.ui.unit.dp
import ua.zp.svitlo.data.Power
import ua.zp.svitlo.data.Schedule
import java.time.Duration
import java.time.ZonedDateTime

/** Today's outages as a segmented list: tiles 2dp apart, 24dp outer / 6dp inner corners. */
@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
fun OutageList(schedule: Schedule, now: ZonedDateTime, modifier: Modifier = Modifier) {
    val day = schedule.day(now.toLocalDate()) ?: return
    val outages = day.intervals().filter { it.power != Power.ON }
    val start = now.toLocalDate().atStartOfDay()
    val nowLdt = now.toLocalDateTime()
    // The current one, or else the next upcoming one, gets the cookie badge.
    val highlight = outages.indexOfFirst { start.plusMinutes(it.toSlot * 30L) > nowLdt }
    Column(modifier, verticalArrangement = Arrangement.spacedBy(2.dp)) {
        if (outages.isEmpty()) {
            Tile(RoundedCornerShape(24.dp)) { Text("Сьогодні відключень немає", style = MaterialTheme.typography.titleMedium) }
            return@Column
        }
        outages.forEachIndexed { i, iv ->
            val from = start.plusMinutes(iv.fromSlot * 30L); val to = start.plusMinutes(iv.toSlot * 30L)
            val past = to <= nowLdt
            val trailing = when {
                past -> "минуло"
                from <= nowLdt -> "зараз"
                else -> "за " + durationText(Duration.between(nowLdt, from).toMinutes())
            }
            val top = if (i == 0) 24.dp else 6.dp
            val bottom = if (i == outages.lastIndex) 24.dp else 6.dp
            Tile(RoundedCornerShape(top, top, bottom, bottom), Modifier.alpha(if (past) 0.5f else 1f)) {
                Leading(i == highlight, iv.power)
                Spacer(Modifier.width(16.dp))
                Column(Modifier.weight(1f)) {
                    Text("${iv.from} – ${iv.to}", style = MaterialTheme.typography.titleMedium)
                    Text(
                        if (iv.power == Power.OFF) "Без світла · ${hoursText(iv.toSlot - iv.fromSlot)}" else "Можливе відключення",
                        style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant,
                    )
                }
                Text(trailing, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.onSurfaceVariant)
            }
        }
    }
}

@Composable
private fun Tile(shape: RoundedCornerShape, modifier: Modifier = Modifier, content: @Composable RowScope.() -> Unit) =
    Surface(modifier.fillMaxWidth(), shape = shape, color = MaterialTheme.colorScheme.surfaceContainer) {
        Row(Modifier.padding(horizontal = 16.dp, vertical = 14.dp), verticalAlignment = Alignment.CenterVertically, content = content)
    }

@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
private fun Leading(highlight: Boolean, power: Power) {
    val cs = MaterialTheme.colorScheme
    val shape = if (highlight) MaterialShapes.Cookie7Sided.toShape() else RoundedCornerShape(14.dp)
    val bg = if (highlight) cs.secondaryContainer else cs.surfaceContainerHigh
    Box(Modifier.size(44.dp).clip(shape).background(bg), contentAlignment = Alignment.Center) {
        Icon(if (power == Power.OFF) Icons.Filled.PowerOff else Icons.Filled.Bolt, null,
            tint = if (highlight) cs.onSecondaryContainer else cs.onSurfaceVariant, modifier = Modifier.size(22.dp))
    }
}
