package ua.zp.svitlo.ui

import android.content.Intent
import android.net.Uri
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.*
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.filled.Check
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.role
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import androidx.glance.appwidget.updateAll
import kotlinx.coroutines.launch
import ua.zp.svitlo.BuildConfig
import ua.zp.svitlo.data.*
import ua.zp.svitlo.widget.*

/** "ВІДЖЕТ": background style, font, exact-alarm switch, update check. */
@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
fun WidgetSettings(settings: Settings, canExact: Boolean, modifier: Modifier = Modifier) {
    val ctx = LocalContext.current
    val scope = rememberCoroutineScope()
    var fontsOpen by remember { mutableStateOf(false) }
    Section(modifier) {
        SectionLabel("Віджет")
        val style = styleOf(settings.bgAlpha)
        val options = listOf(Triple(WidgetStyle.NONE, "Без фону", 0f), Triple(WidgetStyle.SCRIM, "Затемнення", 0.4f), Triple(WidgetStyle.CARD, "Картка", 1f))
        ButtonGroup(
            overflowIndicator = {},
            horizontalArrangement = Arrangement.spacedBy(ButtonGroupDefaults.ConnectedSpaceBetween),
        ) {
            val group = this
            options.forEachIndexed { i, (st, label, alpha) -> customItem(buttonGroupContent = {
                val src = remember { MutableInteractionSource() }
                val checked = style == st
                ToggleButton(
                    checked = checked,
                    onCheckedChange = { scope.launch { Prefs.setBgAlpha(ctx, alpha); reinflateAll(ctx) } },
                    interactionSource = src,
                    shapes = when (i) {
                        0 -> ButtonGroupDefaults.connectedLeadingButtonShapes()
                        options.lastIndex -> ButtonGroupDefaults.connectedTrailingButtonShapes()
                        else -> ButtonGroupDefaults.connectedMiddleButtonShapes()
                    },
                    colors = ToggleButtonDefaults.toggleButtonColors(
                        containerColor = MaterialTheme.colorScheme.surfaceContainerHigh,
                        contentColor = MaterialTheme.colorScheme.onSurface,
                        checkedContainerColor = MaterialTheme.colorScheme.secondaryContainer,
                        checkedContentColor = MaterialTheme.colorScheme.onSecondaryContainer,
                    ),
                    contentPadding = PaddingValues(horizontal = 8.dp),
                    modifier = with(group) { Modifier.weight(1f).animateWidth(src) }.heightIn(min = 48.dp).semantics { role = Role.RadioButton },
                ) {
                    if (checked) { Icon(Icons.Filled.Check, null, Modifier.size(18.dp)); Spacer(Modifier.width(4.dp)) }
                    Text(label, maxLines = 1)
                }
            }, menuContent = {}) }
        }
        Text(
            "«Без фону» виглядає як рідні рядки Niagara Launcher; «Затемнення» додає легку тінь для яскравих шпалер.",
            style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant,
        )
        val fontName = widgetFont(settings.widgetFont)?.label ?: "Системний"
        SettingRow("Шрифт віджета", onClick = { fontsOpen = true }) {
            Text(fontName, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant)
            Icon(Icons.AutoMirrored.Filled.KeyboardArrowRight, null)
        }
        val openExact = {
            ctx.startActivity(Intent(android.provider.Settings.ACTION_REQUEST_SCHEDULE_EXACT_ALARM, Uri.parse("package:${ctx.packageName}")))
        }
        SettingRow(
            "Точне оновлення",
            if (canExact) "Віджет перемикається точно в момент відключення" else "Без дозволу Android може оновити віджет на кілька хвилин пізніше",
            onClick = openExact,
        ) { Switch(checked = canExact, onCheckedChange = { openExact() }) }
    }
    if (fontsOpen) FontSheet(settings.widgetFont, onDismiss = { fontsOpen = false }) { id ->
        scope.launch { Prefs.setWidgetFont(ctx, id); ScheduleWidget().updateAll(ctx) }
    }
}

@Composable
private fun SettingRow(title: String, subtitle: String? = null, onClick: () -> Unit, trailing: @Composable RowScope.() -> Unit) =
    Surface(onClick = onClick, color = MaterialTheme.colorScheme.surfaceContainer, shape = MaterialTheme.shapes.large) {
        Row(Modifier.fillMaxWidth().heightIn(min = 56.dp).padding(vertical = 6.dp), verticalAlignment = Alignment.CenterVertically) {
            Column(Modifier.weight(1f)) {
                Text(title, style = MaterialTheme.typography.titleMedium)
                subtitle?.let { Text(it, style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant) }
            }
            Spacer(Modifier.width(12.dp))
            trailing()
        }
    }
