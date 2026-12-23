package ua.zp.svitlo.ui

import androidx.compose.animation.animateContentSize
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Close
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import kotlinx.coroutines.launch
import ua.zp.svitlo.data.*
import ua.zp.svitlo.widget.redrawAll

/** "АДРЕСА": autocomplete (or free-text search if the table failed), saved addresses, queue grid. */
@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
fun AddressCard(
    settings: Settings, current: Place?, addresses: AddressViewModel, onSelect: (String) -> Unit,
    onRemoved: (Place) -> Unit, modifier: Modifier = Modifier,
) {
    val ctx = LocalContext.current
    val scope = rememberCoroutineScope()
    var address by remember { mutableStateOf("") }
    var matches by remember { mutableStateOf<List<AddressMatch>>(emptyList()) }
    var busy by remember { mutableStateOf(false) }
    var error by remember { mutableStateOf<String?>(null) }
    val focus = androidx.compose.ui.platform.LocalFocusManager.current
    val keyboard = androidx.compose.ui.platform.LocalSoftwareKeyboardController.current

    fun choose(label: String, queue: String) = scope.launch {
        focus.clearFocus(true); keyboard?.hide()
        Prefs.addPlace(ctx, label, queue)
        matches = emptyList()
        Prefs.get(ctx).places.firstOrNull { it.label == label && it.queue == queue }?.let { onSelect(it.id) }
        RefreshWorker.refreshNow(ctx)
        // Again once the suggestion popup has closed: it hands focus back to the text field.
        kotlinx.coroutines.delay(150); focus.clearFocus(true); keyboard?.hide()
    }

    fun search() = scope.launch {
        focus.clearFocus(); keyboard?.hide()
        busy = true; error = null
        runCatching { ScheduleRepository.findQueue(ctx, address.trim()) }
            .onSuccess {
                matches = it
                if (it.isEmpty()) error = "Адресу не знайдено. Спробуйте інакше або оберіть чергу вручну."
                else if (it.size == 1 && !it[0].notSwitchedOff) choose(it[0].label, it[0].queue)
            }
            .onFailure { error = "Не вдалося виконати пошук: ${it.message}" }
        busy = false
    }

    Section(modifier) {
        SectionLabel("Адреса")
        val table = addresses.table
        when {
            table != null -> AddressPicker(table) { m -> if (m.notSwitchedOff) matches = listOf(m) else choose(m.label, m.queue) }
            addresses.loading -> Row(verticalAlignment = Alignment.CenterVertically) {
                LoadingIndicator(Modifier.size(36.dp))
                Spacer(Modifier.width(8.dp))
                Text("Завантаження списку адрес…", style = MaterialTheme.typography.bodyMedium)
            }
            // Table failed to load: old free-text search.
            else -> PillField(address, { address = it }, "Вулиця, будинок", ::search, goEnabled = address.isNotBlank() && !busy)
        }
        error?.let { Text(it, color = MaterialTheme.colorScheme.error, style = MaterialTheme.typography.bodyMedium) }
        matches.forEach { m ->
            Surface(
                onClick = { choose(m.label, m.queue) }, enabled = !m.notSwitchedOff,
                shape = RoundedCornerShape(20.dp), color = MaterialTheme.colorScheme.surfaceContainerHigh,
            ) {
                ListItem(
                    headlineContent = { Text(m.label) },
                    supportingContent = { Text(if (m.notSwitchedOff) "Не вимикається за графіком погодинних відключень" else "Черга ${m.queue}") },
                    colors = ListItemDefaults.colors(containerColor = androidx.compose.ui.graphics.Color.Transparent),
                )
            }
        }
        current?.let { Found(it) }
        // Shown even for a single address, so the list never silently disappears after a removal.
        if (settings.places.isNotEmpty()) SavedPlaces(settings.places, current, onSelect, onRemoved)
        SectionLabel("Або оберіть чергу", Modifier.padding(top = 4.dp))
        QueueGrid(current?.queue) { q -> choose("Черга $q", q) }
    }
}

@Composable
private fun Found(place: Place) = Row(verticalAlignment = Alignment.CenterVertically) {
    Text(if (place.label.startsWith("Черга")) "Обрано:" else "Знайдено:", style = MaterialTheme.typography.bodyLarge)
    Spacer(Modifier.width(8.dp))
    Surface(shape = CircleShape, color = MaterialTheme.colorScheme.tertiaryContainer) {
        Text("черга ${place.queue}", style = MaterialTheme.typography.labelLarge, modifier = Modifier.padding(horizontal = 12.dp, vertical = 6.dp))
    }
}

/** Several saved addresses: tap to show one, × to remove. */
@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
private fun SavedPlaces(places: List<Place>, current: Place?, onSelect: (String) -> Unit, onRemoved: (Place) -> Unit) {
    val ctx = LocalContext.current
    val scope = rememberCoroutineScope()
    SectionLabel("Мої адреси", Modifier.padding(top = 4.dp))
    Column(Modifier.animateContentSize(MaterialTheme.motionScheme.defaultSpatialSpec()), verticalArrangement = Arrangement.spacedBy(2.dp)) {
        places.forEachIndexed { i, p -> key(p.id) {
            val top = if (i == 0) 20.dp else 6.dp
            val bottom = if (i == places.lastIndex) 20.dp else 6.dp
            val sel = p.id == current?.id
            Surface(
                onClick = { onSelect(p.id) }, shape = RoundedCornerShape(top, top, bottom, bottom),
                color = if (sel) MaterialTheme.colorScheme.secondaryContainer else MaterialTheme.colorScheme.surfaceContainerHigh,
            ) {
                Row(Modifier.fillMaxWidth().padding(start = 16.dp), verticalAlignment = Alignment.CenterVertically) {
                    Column(Modifier.weight(1f).padding(vertical = 10.dp)) {
                        Text(p.shortLabel, style = MaterialTheme.typography.titleSmall)
                        Text("черга ${p.queue}", style = MaterialTheme.typography.bodySmall)
                    }
                    IconButton(onClick = { scope.launch { Prefs.removePlace(ctx, p.id); redrawAll(ctx); onRemoved(p) } }) {
                        Icon(Icons.Filled.Close, contentDescription = "Видалити")
                    }
                }
            }
        } }
    }
}
