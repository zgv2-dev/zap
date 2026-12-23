package ua.zp.svitlo.widget

import android.app.AlarmManager
import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.os.Build
import android.os.SystemClock
import android.widget.RemoteViews
import ua.zp.svitlo.R

/** Remote Chronometer counting down to [targetEpochMs]; the launcher animates it every second. */
fun countdownViews(ctx: Context, targetEpochMs: Long, dim: Pair<Int, Int>?, font: WidgetFont?): RemoteViews =
    RemoteViews(ctx.packageName, font?.countdownLayout ?: R.layout.countdown).apply {
        val base = SystemClock.elapsedRealtime() + (targetEpochMs - System.currentTimeMillis())
        setChronometer(R.id.countdown, base, "%s", true)
        setChronometerCountDown(R.id.countdown, true)
        if (dim != null) {
            // Day/night pair so light themes still follow dark mode at draw time.
            if (Build.VERSION.SDK_INT >= 31) setColorInt(R.id.countdown, "setTextColor", dim.first, dim.second)
            else setTextColor(R.id.countdown, if (ctx.isNight()) dim.second else dim.first)
        }
    }

/**
 * Redraw the widget right at the next on/off switch so the headline flips on time. Exact when the
 * user allowed it ("Alarms & reminders"); otherwise a window alarm, which Android may delay.
 */
fun scheduleRedrawAt(ctx: Context, epochMs: Long?) {
    val am = ctx.getSystemService(AlarmManager::class.java) ?: return
    val intent = Intent(ctx, ScheduleWidgetReceiver::class.java).setAction(ScheduleWidgetReceiver.ACTION_REDRAW)
    val pi = PendingIntent.getBroadcast(ctx, 1, intent, PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE)
    if (epochMs == null) { am.cancel(pi); return }
    val at = epochMs + 1_000
    if (canExactAlarm(ctx)) am.setExactAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, at, pi)
    else am.setWindow(AlarmManager.RTC_WAKEUP, at, 60_000, pi)
}

fun canExactAlarm(ctx: Context): Boolean =
    Build.VERSION.SDK_INT < 31 || ctx.getSystemService(AlarmManager::class.java).canScheduleExactAlarms()

private fun Context.isNight() =
    (resources.configuration.uiMode and android.content.res.Configuration.UI_MODE_NIGHT_MASK) == android.content.res.Configuration.UI_MODE_NIGHT_YES
