package ua.zp.svitlo.widget

import android.appwidget.AppWidgetManager
import android.appwidget.AppWidgetProvider
import android.content.ComponentName
import android.content.Context
import android.widget.RemoteViews
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import ua.zp.svitlo.R
import ua.zp.svitlo.data.*
import java.time.ZonedDateTime

/**
 * Round widget for One UI's lock-screen row (Samsung tiny/small monotone format, see lock_widget_info):
 * a 24 h ring with a bulb and the next switch time, or the queue when no switch is known (see LockRing). Redrawn with the
 * home widget (each switch and every 15 min).
 */
class LockWidget : AppWidgetProvider() {
    override fun onUpdate(ctx: Context, mgr: AppWidgetManager, ids: IntArray) {
        val pending = goAsync()
        CoroutineScope(Dispatchers.Default).launch { try { updateAll(ctx, Prefs.get(ctx)) } finally { pending.finish() } }
    }

    companion object {
        fun updateAll(ctx: Context, s: Settings) {
            val mgr = AppWidgetManager.getInstance(ctx)
            val ids = mgr.getAppWidgetIds(ComponentName(ctx, LockWidget::class.java))
            if (ids.isEmpty()) return
            val now = ZonedDateTime.now(KYIV)
            val queue = s.places.firstOrNull()?.queue
            val schedule = queue?.let { s.schedules[it] }
            val today = schedule?.day(now.toLocalDate())
            val status = schedule?.statusAt(now)
            val bulb = when {
                today == null -> LockRing.Bulb.NONE
                status?.power == Power.ON -> LockRing.Bulb.ON
                status?.power == Power.MAYBE -> LockRing.Bulb.MAYBE
                else -> LockRing.Bulb.OFF
            }
            val text = status?.changesAt?.let { "%02d:%02d".format(it.hour, it.minute) } ?: queue ?: "—"
            val nowMin = now.hour * 60 + now.minute
            val ring = LockRing.draw({ m -> today?.slots?.getOrNull(m / 30) }, nowMin, bulb, text)
            val open = android.app.PendingIntent.getActivity(ctx, 0,
                android.content.Intent(ctx, ua.zp.svitlo.ui.MainActivity::class.java), android.app.PendingIntent.FLAG_IMMUTABLE)
            ids.forEach { id ->
                val rv = RemoteViews(ctx.packageName, R.layout.lock_ring).apply {
                    setImageViewBitmap(R.id.ring, ring)
                    setOnClickPendingIntent(R.id.ring, open)
                }
                mgr.updateAppWidget(id, rv)
            }
        }
    }
}
