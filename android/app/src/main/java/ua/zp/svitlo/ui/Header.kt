package ua.zp.svitlo.ui

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.LocationOn
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import ua.zp.svitlo.data.Place
import ua.zp.svitlo.ui.theme.Wordmark

/** Wordmark, current address + queue, refresh button. */
@Composable
fun Header(place: Place?, onRefresh: () -> Unit, modifier: Modifier = Modifier) {
    val cs = MaterialTheme.colorScheme
    Row(modifier.fillMaxWidth().padding(top = 12.dp, start = 4.dp), verticalAlignment = Alignment.CenterVertically) {
        Column(Modifier.weight(1f)) {
            Wordmark(46.dp, textColor = cs.onSurface)
            Spacer(Modifier.height(6.dp))
            Row(verticalAlignment = Alignment.CenterVertically) {
                Icon(Icons.Filled.LocationOn, null, Modifier.size(16.dp), tint = cs.onSurfaceVariant)
                Spacer(Modifier.width(4.dp))
                Text(
                    place?.let { if (it.label.startsWith("Черга")) "черга ${it.queue}" else "${it.shortLabel} · черга ${it.queue}" } ?: "Оберіть адресу нижче",
                    style = MaterialTheme.typography.bodyMedium, color = cs.onSurfaceVariant, maxLines = 1, overflow = TextOverflow.Ellipsis,
                )
            }
        }
        FilledTonalIconButton(onClick = onRefresh, shape = RoundedCornerShape(16.dp), modifier = Modifier.size(48.dp)) {
            Icon(Icons.Filled.Refresh, contentDescription = "Оновити")
        }
    }
}

/** Shown when the app was opened to configure a widget: which saved address that widget shows. */
@Composable
fun WidgetPlaceChooser(places: List<Place>, modifier: Modifier = Modifier, onPick: (Place) -> Unit) = Section(modifier) {
    SectionLabel("Адреса для віджета")
    if (places.isEmpty()) Text("Спочатку додайте адресу нижче.", style = MaterialTheme.typography.bodyMedium)
    places.forEach { p ->
        Surface(onClick = { onPick(p) }, shape = RoundedCornerShape(20.dp), color = MaterialTheme.colorScheme.surfaceContainerHigh) {
            ListItem(
                headlineContent = { Text(p.shortLabel) }, supportingContent = { Text("Черга ${p.queue}") },
                colors = ListItemDefaults.colors(containerColor = androidx.compose.ui.graphics.Color.Transparent),
            )
        }
    }
}

/** The data note. */
@Composable
fun Disclaimer(modifier: Modifier = Modifier) = Text(
    "Дані: планові графіки АТ «Запоріжжяобленерго». Аварійні відключення не враховуються.",
    style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant,
    modifier = modifier.padding(horizontal = 8.dp),
)
