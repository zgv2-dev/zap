package ua.zp.svitlo.ui

import android.appwidget.AppWidgetManager
import android.content.ComponentName
import android.widget.FrameLayout
import android.widget.RemoteViews
import androidx.compose.animation.Crossfade
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.AddToHomeScreen
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.DpSize
import androidx.compose.ui.unit.dp
import androidx.compose.ui.viewinterop.AndroidView
import androidx.glance.appwidget.ExperimentalGlanceRemoteViewsApi
import androidx.glance.appwidget.GlanceRemoteViews
import androidx.lifecycle.compose.LifecycleResumeEffect
import ua.zp.svitlo.data.KYIV
import ua.zp.svitlo.data.Place
import ua.zp.svitlo.data.Settings
import ua.zp.svitlo.widget.PlacedWidgets
import ua.zp.svitlo.widget.ScheduleWidgetReceiver
import ua.zp.svitlo.widget.WidgetRoot
import java.time.ZonedDateTime
import java.time.temporal.ChronoUnit

/** Height of the preview: a 4×2 widget on a typical phone. */
private val PREVIEW_H = 190.dp

/**
 * The real widget (same Glance code, rendered to RemoteViews and inflated here) on a home-screen-like
 * backdrop. Re-rendered when settings or the shown address change and every minute; the countdown ticks itself.
 */
@OptIn(ExperimentalGlanceRemoteViewsApi::class)
@Composable
fun WidgetPreview(settings: Settings, place: Place?, now: ZonedDateTime, modifier: Modifier = Modifier) {
    val ctx = LocalContext.current
    // Wallpaper stand-in (reading the real one needs a permission): the theme's 160° gradient.
    val stops = ua.zp.svitlo.ui.theme.LocalPal.current.wall
    val minute = now.truncatedTo(ChronoUnit.MINUTES)
    BoxWithConstraints(modifier.fillMaxWidth().clip(RoundedCornerShape(28.dp)).drawBehind {
        // 160°: from top-left-ish to bottom-right-ish, as in CSS (0° = up, clockwise).
        val a = Math.toRadians(160.0); val dx = (kotlin.math.sin(a) * size.width / 2).toFloat(); val dy = (-kotlin.math.cos(a) * size.height / 2).toFloat()
        drawRect(Brush.linearGradient(stops, start = center - androidx.compose.ui.geometry.Offset(dx, dy), end = center + androidx.compose.ui.geometry.Offset(dx, dy)))
    }.padding(horizontal = 16.dp, vertical = 18.dp)) {
        val width = maxWidth
        var views by remember { mutableStateOf<RemoteViews?>(null) }
        LaunchedEffect(settings, place?.id, minute, width) {
            views = runCatching {
                GlanceRemoteViews().compose(ctx, DpSize(width, PREVIEW_H)) { WidgetRoot(settings, place, ZonedDateTime.now(KYIV)) }.remoteViews
            }.getOrNull()
        }
        Crossfade(views, animationSpec = MaterialTheme.motionScheme.defaultEffectsSpec(), label = "preview") { rv ->
            AndroidView(
                // Look, don't touch: the widget's own tap action would open another copy of this screen.
                factory = { c -> object : FrameLayout(c) { override fun onInterceptTouchEvent(ev: android.view.MotionEvent) = true } },
                update = { frame -> frame.removeAllViews(); rv?.let { frame.addView(it.apply(ctx, frame)) } },
                modifier = Modifier.fillMaxWidth().height(PREVIEW_H),
            )
        }
    }
}

/** "Додати на головний екран" only while no widget is placed; a hint where pinning isn't supported. */
@Suppress("DEPRECATION") // Icons.Filled.AddToHomeScreen has no AutoMirrored twin in icons 1.7.
@Composable
fun PinWidgetButton(modifier: Modifier = Modifier) {
    val ctx = LocalContext.current
    val mgr = ctx.getSystemService(AppWidgetManager::class.java)
    val provider = ComponentName(ctx, ScheduleWidgetReceiver::class.java)
    var placed by remember { mutableStateOf(PlacedWidgets.isPlaced(ctx)) }
    // Re-checked on every resume, and live while open (the receiver updates PlacedWidgets on add/remove).
    LifecycleResumeEffect(Unit) { placed = PlacedWidgets.isPlaced(ctx); onPauseOrDispose { } }
    DisposableEffect(Unit) { val stop = PlacedWidgets.listen(ctx) { placed = PlacedWidgets.isPlaced(ctx) }; onDispose { stop() } }
    val pin = { mgr.requestPinAppWidget(provider, null, ua.zp.svitlo.widget.PinnedReceiver.callback(ctx)); Unit }
    when {
        !mgr.isRequestPinAppWidgetSupported -> Text(
            "Щоб додати віджет, утримуйте палець на порожньому місці головного екрана → Віджети → Світлограф.",
            style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.onSurfaceVariant,
            modifier = modifier.padding(horizontal = 8.dp),
        )
        placed -> Unit // widget already on the home screen: no button at all
        else -> Button(onClick = pin, shape = RoundedCornerShape(24.dp), modifier = modifier.fillMaxWidth().height(64.dp)) {
            Icon(Icons.Filled.AddToHomeScreen, null); Spacer(Modifier.width(10.dp))
            Text("Додати на головний екран", style = MaterialTheme.typography.titleMedium)
        }
    }
}
