package ua.zp.svitlo.ui

import android.Manifest
import android.content.Context
import android.content.Intent
import android.net.Uri
import android.os.Build
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.animation.AnimatedContent
import androidx.compose.animation.animateContentSize
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.togetherWith
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.SystemUpdate
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import ua.zp.svitlo.BuildConfig
import ua.zp.svitlo.update.UpdateWorker

/** Download + install, after sending the user to allow installs from this app if needed. */
private fun startUpdate(ctx: Context, vm: UpdateViewModel) {
    if (!ctx.packageManager.canRequestPackageInstalls()) {
        ctx.startActivity(Intent(android.provider.Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:${ctx.packageName}")))
    } else vm.install(ctx)
}

/**
 * Compact banner at the top when an update was found. Same state and action as [UpdateSection],
 * so both always agree (the banner's button just starts the same download).
 */
@Composable
fun UpdateBanner(vm: UpdateViewModel, modifier: Modifier = Modifier) {
    val info = vm.available ?: return
    val ctx = LocalContext.current
    val notifyPerm = rememberLauncherForActivityResult(ActivityResultContracts.RequestPermission()) { granted ->
        if (granted) UpdateWorker.notify(ctx, info)
    }
    // Ask for notifications only once an update actually exists.
    LaunchedEffect(info.versionCode) { if (Build.VERSION.SDK_INT >= 33) notifyPerm.launch(Manifest.permission.POST_NOTIFICATIONS) }
    val cs = MaterialTheme.colorScheme
    Surface(modifier.fillMaxWidth(), shape = RoundedCornerShape(28.dp), color = cs.tertiaryContainer, contentColor = cs.onTertiaryContainer) {
        Row(Modifier.padding(start = 20.dp, end = 8.dp, top = 6.dp, bottom = 6.dp), verticalAlignment = Alignment.CenterVertically) {
            Icon(Icons.Filled.SystemUpdate, null)
            Spacer(Modifier.width(10.dp))
            Text("Доступне оновлення ${info.versionName}", style = MaterialTheme.typography.titleSmall, modifier = Modifier.weight(1f))
            val p = vm.progress
            if (p != null) Text("${(p * 100).toInt()}%", style = MaterialTheme.typography.labelLarge, modifier = Modifier.padding(12.dp))
            else TextButton(onClick = { startUpdate(ctx, vm) }) { Text("Оновити") }
        }
    }
}

private enum class UpdState { CHECKING, IDLE, AVAILABLE, DOWNLOADING }

/** "Перевірити оновлення · Версія X" that turns into the update card in place. */
@OptIn(ExperimentalMaterial3ExpressiveApi::class)
@Composable
fun UpdateSection(vm: UpdateViewModel, modifier: Modifier = Modifier) {
    val ctx = LocalContext.current
    val state = when {
        vm.progress != null -> UpdState.DOWNLOADING
        vm.available != null -> UpdState.AVAILABLE
        vm.checking -> UpdState.CHECKING
        else -> UpdState.IDLE
    }
    val cs = MaterialTheme.colorScheme
    val highlight = state == UpdState.AVAILABLE || state == UpdState.DOWNLOADING
    Surface(
        modifier = modifier.fillMaxWidth().animateContentSize(MaterialTheme.motionScheme.defaultSpatialSpec()),
        shape = RoundedCornerShape(28.dp),
        color = if (highlight) cs.tertiaryContainer else cs.surfaceContainer,
        contentColor = if (highlight) cs.onTertiaryContainer else cs.onSurface,
        onClick = { if (state == UpdState.IDLE) vm.check(manual = true) },
    ) {
        AnimatedContent(state, transitionSpec = { fadeIn() togetherWith fadeOut() }, label = "update") { st ->
            Column(Modifier.padding(20.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                val info = vm.available
                if (st == UpdState.AVAILABLE || st == UpdState.DOWNLOADING) {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Icon(Icons.Filled.SystemUpdate, null); Spacer(Modifier.width(10.dp))
                        Text("Доступне оновлення ${info?.versionName}", style = MaterialTheme.typography.titleLarge)
                    }
                    info?.notes?.takeIf { it.isNotBlank() }?.let { Text(it, style = MaterialTheme.typography.bodyMedium) }
                    Text("Зараз: ${BuildConfig.VERSION_NAME}", style = MaterialTheme.typography.bodySmall)
                    vm.progress?.let { LinearWavyProgressIndicator(progress = { it }, modifier = Modifier.fillMaxWidth()) }
                    vm.message?.let { Text(it, style = MaterialTheme.typography.bodySmall) }
                    Button(onClick = { startUpdate(ctx, vm) }, enabled = st == UpdState.AVAILABLE, modifier = Modifier.fillMaxWidth().height(52.dp)) {
                        Text(if (st == UpdState.DOWNLOADING) "Завантаження…" else "Оновити")
                    }
                } else Row(verticalAlignment = Alignment.CenterVertically) {
                    Column(Modifier.weight(1f)) {
                        Text("Перевірити оновлення", style = MaterialTheme.typography.titleMedium)
                        Text(
                            "Версія ${BuildConfig.VERSION_NAME}" + (vm.message?.let { " · $it" } ?: ""),
                            style = MaterialTheme.typography.bodySmall, color = cs.onSurfaceVariant,
                        )
                    }
                    when {
                        st == UpdState.CHECKING -> LoadingIndicator(Modifier.size(32.dp))
                        vm.message == "Остання версія" -> Icon(Icons.Filled.CheckCircle, null, tint = cs.primary)
                    }
                }
            }
        }
    }
}
