package ua.zp.svitlo.ui

import android.content.Context
import android.content.Intent
import android.net.Uri
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.LifecycleResumeEffect

/**
 * Earlier app IDs: ua.zp.svitlo.widget (up to 2.11), com.zgv2.zap (a short-lived 3.0 build), dev.zgv2.zap (3.0 to 1.1.14) and dev.zgv2.svitlograph (1.2.x).
 * Android treats the new ID as a separate app, so an old copy stays installed.
 */
private val OLD_PACKAGES = listOf("ua.zp.svitlo.widget", "com.zgv2.zap", "dev.zgv2.zap", "dev.zgv2.svitlograph")

private fun installedOldApp(ctx: Context) =
    OLD_PACKAGES.firstOrNull { runCatching { ctx.packageManager.getPackageInfo(it, 0) }.isSuccess }

/** "Стара версія Світлографа ще встановлена" with an uninstall button; gone once the old app is removed (re-checked on resume). */
@Composable
fun OldAppCard(modifier: Modifier = Modifier) {
    val ctx = LocalContext.current
    var old by remember { mutableStateOf(installedOldApp(ctx)) }
    LifecycleResumeEffect(Unit) { old = installedOldApp(ctx); onPauseOrDispose { } }
    val pkg = old ?: return
    Surface(color = MaterialTheme.colorScheme.secondaryContainer, shape = RoundedCornerShape(28.dp), modifier = modifier.fillMaxWidth()) {
        Column(Modifier.padding(20.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Text("Стара версія Світлографа ще встановлена", style = MaterialTheme.typography.titleMedium)
            Text(
                "Тепер Світлограф — окремий застосунок. Стару версію можна видалити. Адресу доведеться ввести знову, а віджет — додати заново.",
                style = MaterialTheme.typography.bodyMedium,
            )
            Button(onClick = { ctx.startActivity(Intent(Intent.ACTION_DELETE, Uri.parse("package:$pkg"))) }, shape = RoundedCornerShape(20.dp)) {
                Text("Видалити стару")
            }
        }
    }
}
