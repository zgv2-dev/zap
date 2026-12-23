package ua.zp.svitlo.widget

import android.appwidget.AppWidgetManager
import android.content.ComponentName
import android.content.Context
import android.content.SharedPreferences

/**
 * Which widget ids are really on a home screen. AppWidgetManager.getAppWidgetIds can't tell: One UI
 * returns ids even on a fresh install with nothing placed (its picker binds live preview instances,
 * which also get updates and sizes), and keeps ids after removal. So an id counts only when we know
 * it was placed (our pin request succeeded, or the launcher opened our configure screen for it), it
 * wasn't deleted since, and the system still lists it. A widget added straight from the launcher's
 * picker may go uncounted: the button then offers adding one more, which is harmless.
 */
object PlacedWidgets {
    private const val KEY = "placed_ids"
    private fun prefs(ctx: Context): SharedPreferences = ctx.getSharedPreferences("widgets", Context.MODE_PRIVATE)
    private fun ids(ctx: Context) = AppWidgetManager.getInstance(ctx)
        .getAppWidgetIds(ComponentName(ctx, ScheduleWidgetReceiver::class.java)).toSet()

    fun add(ctx: Context, ids: IntArray) = edit(ctx) { it + ids.map(Int::toString) }
    fun remove(ctx: Context, ids: IntArray) = edit(ctx) { it - ids.map(Int::toString).toSet() }
    fun clear(ctx: Context) = edit(ctx) { emptySet() }

    fun isPlaced(ctx: Context): Boolean {
        val mgr = AppWidgetManager.getInstance(ctx)
        val tracked = tracked(ctx).orEmpty()
        return ids(ctx).any { it.toString() in tracked && mgr.getAppWidgetInfo(it) != null }
    }

    /** Calls [onChange] whenever the set changes (widget added or removed while the app is open). */
    fun listen(ctx: Context, onChange: () -> Unit): () -> Unit {
        val l = SharedPreferences.OnSharedPreferenceChangeListener { _, k -> if (k == KEY) onChange() }
        prefs(ctx).registerOnSharedPreferenceChangeListener(l)
        return { prefs(ctx).unregisterOnSharedPreferenceChangeListener(l) }
    }

    private fun tracked(ctx: Context): Set<String>? = prefs(ctx).getStringSet(KEY, null)

    private fun edit(ctx: Context, change: (Set<String>) -> Set<String>) {
        val next = change(tracked(ctx).orEmpty())
        prefs(ctx).edit().putStringSet(KEY, HashSet(next)).apply()
    }
}
