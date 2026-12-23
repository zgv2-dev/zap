package ua.zp.svitlo.ui

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.role
import androidx.compose.ui.semantics.selected
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import kotlinx.coroutines.launch
import ua.zp.svitlo.data.Prefs
import ua.zp.svitlo.ui.theme.Pal
import ua.zp.svitlo.ui.theme.ZapThemeId
import ua.zp.svitlo.widget.AppIcon
import ua.zp.svitlo.widget.reinflateAll

/** "ТЕМА": round swatches, four per row; picking one recolours the app, the widget and the launcher icon. */
@Composable
fun ThemePicker(currentId: String, modifier: Modifier = Modifier) {
    val ctx = LocalContext.current
    val scope = rememberCoroutineScope()
    val current = ZapThemeId.of(currentId)
    val dark = isSystemInDarkTheme()
    Section(modifier) {
        SectionLabel("Тема")
        ZapThemeId.entries.chunked(4).forEach { row ->
            Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceEvenly) {
                row.forEach { t ->
                    Swatch(t.pal(dark), selected = t == current, label = t.label) {
                        if (t != current) scope.launch {
                            Prefs.setTheme(ctx, t.id)
                            reinflateAll(ctx)
                            AppIcon.apply(ctx, t)
                        }
                    }
                }
            }
        }
        Text(
            current.label + if (current.fixed) " · завжди темна" else "",
            Modifier.fillMaxWidth(), style = MaterialTheme.typography.titleSmall.copy(fontWeight = FontWeight.Bold),
            textAlign = androidx.compose.ui.text.style.TextAlign.Center,
        )
        Text(
            "Іконка Світлографа на головному екрані теж змінить колір; деякі лаунчери на мить прибирають її з робочого столу.",
            style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.onSurfaceVariant,
        )
    }
}

/** Left half: the theme's surface; top right: power-on colour; bottom right: outage chip colour. */
@Composable
private fun Swatch(pal: Pal, selected: Boolean, label: String, onClick: () -> Unit) {
    val ring = MaterialTheme.colorScheme.primary
    Box(
        Modifier.size(64.dp).clip(CircleShape)
            .then(if (selected) Modifier.border(3.dp, ring, CircleShape) else Modifier)
            .clickable(onClick = onClick)
            .semantics { role = Role.RadioButton; this.selected = selected; contentDescription = label },
        contentAlignment = Alignment.Center,
    ) {
        Canvas(Modifier.size(52.dp)) {
            drawArc(pal.surface, 90f, 180f, useCenter = true)
            drawArc(pal.bar, -90f, 90f, useCenter = true)
            drawArc(pal.ec, 0f, 90f, useCenter = true)
            drawCircle(Color.Gray.copy(alpha = 0.35f), style = Stroke(1.dp.toPx()), center = Offset(size.width / 2, size.height / 2))
        }
    }
}
