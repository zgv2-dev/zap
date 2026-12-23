package ua.zp.svitlo.ui

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.unit.dp
import ua.zp.svitlo.widget.SYSTEM_FONT
import ua.zp.svitlo.widget.WIDGET_FONTS
import ua.zp.svitlo.widget.widgetFont

/** Widget font picker: each font previewed in itself. */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun FontSheet(current: String, onDismiss: () -> Unit, onPick: (String) -> Unit) {
    ModalBottomSheet(onDismissRequest = onDismiss) {
        Column(Modifier.verticalScroll(rememberScrollState()).padding(horizontal = 16.dp).padding(bottom = 24.dp)) {
            SectionLabel("Шрифт віджета", Modifier.padding(start = 8.dp, bottom = 8.dp))
            Text(
                "Шрифти з Niagara Launcher. «Лише цифри» — шрифт без українських літер: зміняться тільки цифри й час, літери будуть системним шрифтом.",
                style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier.padding(start = 8.dp, bottom = 8.dp),
            )
            val systemSelected = current == SYSTEM_FONT || widgetFont(current) == null
            FontRow("Системний", null, null, systemSelected) { onPick(SYSTEM_FONT) }
            WIDGET_FONTS.forEach { f ->
                FontRow(f.label, FontFamily(Font(f.preview)), "лише цифри".takeIf { f.latinOnly }, current == f.id) { onPick(f.id) }
            }
        }
    }
}

@Composable
private fun FontRow(label: String, family: FontFamily?, note: String?, selected: Boolean, onClick: () -> Unit) = ListItem(
    headlineContent = { Text("$label  12:30", fontFamily = family, style = MaterialTheme.typography.titleMedium.let { if (family != null) it.copy(fontFamily = family) else it }) },
    supportingContent = note?.let { { Text(it) } },
    leadingContent = { RadioButton(selected = selected, onClick = onClick) },
    modifier = Modifier.clickable(onClick = onClick),
    colors = ListItemDefaults.colors(containerColor = MaterialTheme.colorScheme.surfaceContainerLow),
)
