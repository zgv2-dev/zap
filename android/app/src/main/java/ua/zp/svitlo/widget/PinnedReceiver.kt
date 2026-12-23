package ua.zp.svitlo.widget

import android.app.PendingIntent
import android.appwidget.AppWidgetManager
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent

/** Our requestPinAppWidget succeeded: the launcher reports the new widget's id here. */
class PinnedReceiver : BroadcastReceiver() {
    override fun onReceive(ctx: Context, intent: Intent) {
        val id = intent.getIntExtra(AppWidgetManager.EXTRA_APPWIDGET_ID, AppWidgetManager.INVALID_APPWIDGET_ID)
        if (id != AppWidgetManager.INVALID_APPWIDGET_ID) PlacedWidgets.add(ctx, intArrayOf(id))
    }

    companion object {
        /** Success callback for requestPinAppWidget; mutable so the launcher can add the widget id. */
        fun callback(ctx: Context): PendingIntent = PendingIntent.getBroadcast(
            ctx, 2, Intent(ctx, PinnedReceiver::class.java),
            PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_MUTABLE,
        )
    }
}
