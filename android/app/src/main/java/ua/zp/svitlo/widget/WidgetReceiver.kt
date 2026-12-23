package ua.zp.svitlo.widget

import android.appwidget.AppWidgetManager
import android.content.ComponentName
import android.content.Context
import android.widget.RemoteViews
import ua.zp.svitlo.R
import ua.zp.svitlo.data.Prefs
import android.content.Intent
import androidx.datastore.preferences.core.longPreferencesKey
import androidx.glance.appwidget.GlanceAppWidget
import androidx.glance.appwidget.GlanceAppWidgetManager
import androidx.glance.appwidget.GlanceAppWidgetReceiver
import androidx.glance.appwidget.state.updateAppWidgetState
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch

class ScheduleWidgetReceiver : GlanceAppWidgetReceiver() {
    override val glanceAppWidget: GlanceAppWidget = ScheduleWidget()

    // Forget removed widgets (see PlacedWidgets).
    override fun onDeleted(context: Context, appWidgetIds: IntArray) {
        PlacedWidgets.remove(context, appWidgetIds)
        super.onDeleted(context, appWidgetIds)
    }

    override fun onDisabled(context: Context) {
        PlacedWidgets.clear(context)
        super.onDisabled(context)
    }

    /** Switch-time alarm, boot and clock changes: redraw (which also reschedules the next alarm). */
    override fun onReceive(context: Context, intent: Intent) {
        if (intent.action !in REDRAW_ACTIONS) return super.onReceive(context, intent)
        val pending = goAsync()
        CoroutineScope(Dispatchers.Default).launch {
            try {
                // After an app update: widgets placed by an older version may hold stale views (2.4 and older).
                if (intent.action == Intent.ACTION_MY_PACKAGE_REPLACED) reinflateAll(context) else redrawAll(context)
            } finally { pending.finish() }
        }
    }

    companion object {
        const val ACTION_REDRAW = "ua.zp.svitlo.REDRAW"
        private val REDRAW_ACTIONS = setOf(
            ACTION_REDRAW, Intent.ACTION_BOOT_COMPLETED, Intent.ACTION_TIME_CHANGED, Intent.ACTION_TIMEZONE_CHANGED,
            Intent.ACTION_MY_PACKAGE_REPLACED,
        )
    }
}

internal val REDRAW_TICK = longPreferencesKey("redraw_tick")

/** Re-render every widget with the current time (plain updateAll doesn't recompose a live session). */
suspend fun redrawAll(ctx: Context) {
    GlanceAppWidgetManager(ctx).getGlanceIds(ScheduleWidget::class.java).forEach { id ->
        updateAppWidgetState(ctx, id) { it[REDRAW_TICK] = System.currentTimeMillis() }
        ScheduleWidget().update(ctx, id)
    }
    LockWidget.updateAll(ctx, Prefs.get(ctx))
}

/**
 * Full re-inflation of every placed widget. Launchers (One UI among them) may re-apply new
 * RemoteViews onto the views they already inflated, so a background or corner clip the new style
 * no longer sets would stay. A full update with a different layout makes them drop those views;
 * the real widget is then drawn into fresh ones.
 */
suspend fun reinflateAll(ctx: Context) {
    val mgr = AppWidgetManager.getInstance(ctx)
    val ids = mgr.getAppWidgetIds(ComponentName(ctx, ScheduleWidgetReceiver::class.java))
    if (ids.isNotEmpty()) mgr.updateAppWidget(ids, RemoteViews(ctx.packageName, R.layout.widget_blank))
    redrawAll(ctx)
}
