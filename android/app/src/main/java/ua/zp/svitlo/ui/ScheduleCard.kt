package ua.zp.svitlo.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import ua.zp.svitlo.data.Schedule
import java.time.LocalDate
import java.time.ZonedDateTime
import java.time.format.DateTimeFormatter

private val DAY = DateTimeFormatter.ofPattern("EE, d MMMM", UK)

/** "ГРАФІК": today's and tomorrow's bars with hour ticks and a legend. */
@Composable
fun ScheduleCard(schedule: Schedule, now: ZonedDateTime, modifier: Modifier = Modifier) {
    val card = MaterialTheme.colorScheme.surfaceContainer
    Section(modifier) {
        SectionLabel("Графік")
        val today = now.toLocalDate()
        DayRow("Сьогодні", today)
        val todayDay = schedule.day(today)
        if (todayDay == null) Note("Графік на сьогодні ще не опубліковано")
        else {
            DayBar(todayDay, (now.hour * 60 + now.minute) / 1440f, card, delayMs = 150)
            Ticks()
        }
        Spacer(Modifier.height(4.dp))
        val tomorrow = today.plusDays(1)
        DayRow("Завтра", tomorrow)
        val tomorrowDay = schedule.day(tomorrow)
        if (tomorrowDay == null) Note("Графік на завтра ще не опубліковано")
        else {
            DayBar(tomorrowDay, null, card, delayMs = 270)
            Ticks()
        }
        Legend()
    }
}

@Composable
private fun DayRow(title: String, date: LocalDate) = Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.Bottom) {
    Text(title, style = MaterialTheme.typography.titleMedium)
    Spacer(Modifier.weight(1f))
    Text(date.format(DAY), style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant)
}

@Composable
private fun Note(text: String) =
    Text(text, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant)

@Composable
private fun Ticks() = Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
    listOf("00", "06", "12", "18", "24").forEach {
        Text(it, style = MaterialTheme.typography.labelSmall, color = MaterialTheme.colorScheme.onSurfaceVariant)
    }
}

@Composable
private fun Legend() {
    val cs = MaterialTheme.colorScheme
    val bars = ua.zp.svitlo.ui.theme.barColors()
    Row(horizontalArrangement = Arrangement.spacedBy(16.dp)) {
        Swatch(bars.on, "світло")
        Swatch(cs.surfaceContainerHighest, "відключення", border = cs.outline.copy(alpha = 0.5f))
        Swatch(bars.maybe, "можливе")
    }
}

@Composable
private fun Swatch(color: Color, label: String, border: Color? = null) = Row(verticalAlignment = Alignment.CenterVertically) {
    var m = Modifier.size(12.dp).background(color, RoundedCornerShape(4.dp))
    if (border != null) m = m.then(Modifier.background(border.copy(alpha = 0.15f), RoundedCornerShape(4.dp)))
    Box(m)
    Spacer(Modifier.width(6.dp))
    Text(label, style = MaterialTheme.typography.labelMedium, color = MaterialTheme.colorScheme.onSurfaceVariant)
}
