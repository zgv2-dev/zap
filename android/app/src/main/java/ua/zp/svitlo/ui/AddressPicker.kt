package ua.zp.svitlo.ui

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.focus.FocusRequester
import androidx.compose.ui.focus.focusRequester
import androidx.compose.ui.platform.LocalFocusManager
import androidx.compose.ui.platform.LocalSoftwareKeyboardController
import androidx.compose.ui.text.input.ImeAction
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.launch
import ua.zp.svitlo.data.AddressBook
import ua.zp.svitlo.data.AddressMatch
import ua.zp.svitlo.data.AddressTable
import ua.zp.svitlo.data.House
import androidx.compose.ui.unit.dp

/** Address table downloaded fresh each time the screen opens; memory only, no disk cache. */
class AddressViewModel : ViewModel() {
    var table by mutableStateOf<AddressTable?>(null)
        private set
    var loading by mutableStateOf(true)
        private set

    init {
        viewModelScope.launch {
            table = runCatching { AddressBook.table() }.getOrNull()
            loading = false
        }
    }
}

/**
 * Street field with suggestions, then a house field with that street's numbers. Suggestions are
 * inline (no popup), so nothing steals focus back; picking a house closes the keyboard.
 */
@OptIn(ExperimentalLayoutApi::class)
@Composable
fun AddressPicker(table: AddressTable, onPick: (AddressMatch) -> Unit) {
    var streetText by remember { mutableStateOf("") }
    var street by remember { mutableStateOf<String?>(null) }
    var houseText by remember { mutableStateOf("") }
    var picked by remember { mutableStateOf(false) }
    val houseFocus = remember { FocusRequester() }
    val focus = LocalFocusManager.current
    val keyboard = LocalSoftwareKeyboardController.current
    fun dismissKeyboard() { focus.clearFocus(true); keyboard?.hide() }
    // A street was just picked: jump to the house field once it exists.
    var focusHouse by remember { mutableStateOf(false) }

    val streets = remember(streetText, street) { if (street == null) table.streets(streetText) else emptyList() }
    fun pickStreet(s: String) { street = s; streetText = s; focusHouse = true }
    PillField(
        value = streetText,
        onValueChange = { streetText = it; street = null; houseText = ""; picked = false },
        placeholder = "Вулиця, напр. Соборний",
        onGo = { streets.firstOrNull()?.let(::pickStreet) },
        goEnabled = street == null && streets.isNotEmpty(),
        imeAction = ImeAction.Next,
    )
    if (streets.isNotEmpty()) Suggestions(streets.map { it to it }) { pickStreet(it) }

    val st = street ?: return
    val houses = remember(st, houseText) { table.houses(st, houseText).take(30) }
    fun pickHouse(h: House) { houseText = h.number; picked = true; dismissKeyboard(); onPick(h.match) }
    LaunchedEffect(focusHouse) { if (focusHouse) { runCatching { houseFocus.requestFocus() }; focusHouse = false } }
    PillField(
        value = houseText,
        onValueChange = { houseText = it; picked = false },
        placeholder = "Будинок",
        onGo = { houses.firstOrNull()?.let(::pickHouse) },
        goEnabled = houses.isNotEmpty(),
        imeAction = ImeAction.Done,
        // Done: take the exact number typed, else the top suggestion; always close the keyboard.
        onImeAction = { (houses.firstOrNull { it.number.equals(houseText.trim(), true) } ?: houses.firstOrNull())?.let(::pickHouse) ?: dismissKeyboard() },
        modifier = Modifier.focusRequester(houseFocus),
    )
    if (!picked && houses.isNotEmpty()) FlowRow(horizontalArrangement = Arrangement.spacedBy(6.dp), verticalArrangement = Arrangement.spacedBy(6.dp)) {
        houses.forEach { h ->
            Surface(onClick = { pickHouse(h) }, shape = CircleShape, color = MaterialTheme.colorScheme.surfaceContainerHigh) {
                Text(h.number, style = MaterialTheme.typography.labelLarge, modifier = Modifier.padding(horizontal = 14.dp, vertical = 10.dp))
            }
        }
    }
}

/** Inline suggestion list: tiles 2dp apart, rounded ends. */
@Composable
private fun Suggestions(items: List<Pair<String, String>>, onPick: (String) -> Unit) = Column(verticalArrangement = Arrangement.spacedBy(2.dp)) {
    items.forEachIndexed { i, (key, label) ->
        val top = if (i == 0) 20.dp else 6.dp
        val bottom = if (i == items.lastIndex) 20.dp else 6.dp
        Surface(onClick = { onPick(key) }, shape = RoundedCornerShape(top, top, bottom, bottom), color = MaterialTheme.colorScheme.surfaceContainerHigh) {
            Text(label, style = MaterialTheme.typography.bodyLarge, modifier = Modifier.fillMaxWidth().padding(horizontal = 18.dp, vertical = 12.dp))
        }
    }
}
