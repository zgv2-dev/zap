package ua.zp.svitlo.data

import android.content.Context
import androidx.datastore.preferences.core.MutablePreferences
import androidx.datastore.preferences.core.Preferences
import androidx.datastore.preferences.core.edit
import androidx.datastore.preferences.core.floatPreferencesKey
import androidx.datastore.preferences.core.stringPreferencesKey
import androidx.datastore.preferences.preferencesDataStore
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.map
import kotlinx.serialization.Serializable
import kotlinx.serialization.builtins.ListSerializer
import kotlinx.serialization.builtins.MapSerializer
import kotlinx.serialization.builtins.serializer
import kotlinx.serialization.json.Json

private val Context.store by preferencesDataStore("svitlo")

/** A saved address; [label] is what the user picked, e.g. "пр. Соборний, 1" or "Черга 3.2". */
@Serializable
data class Place(val id: String, val label: String, val queue: String) {
    /** Label without the " · не вимикається: …" note, for tight spaces. */
    val shortLabel get() = label.substringBefore(" · ")
}

data class Settings(
    val places: List<Place> = emptyList(),
    /** queue → latest schedule. */
    val schedules: Map<String, Schedule> = emptyMap(),
    /** Widget background: 0 = none (default, native look in Niagara), ~0.4 = dark backdrop, 1 = pastel card. */
    val bgAlpha: Float = 0f,
    /** WidgetFont id, or "system". */
    val widgetFont: String = "system",
    /** appWidgetId → Place.id. */
    val widgetPlaces: Map<Int, String> = emptyMap(),
    /** ZapThemeId id; recolours the app, the widget and the launcher icon. */
    val theme: String = "warm",
) {
    /** The place a widget shows: its chosen one, else the first saved. */
    fun placeFor(appWidgetId: Int): Place? =
        widgetPlaces[appWidgetId]?.let { id -> places.firstOrNull { it.id == id } } ?: places.firstOrNull()
}

object Prefs {
    private val PLACES = stringPreferencesKey("places_json")
    private val SCHEDULES = stringPreferencesKey("schedules_json")
    private val WIDGET_PLACES = stringPreferencesKey("widget_places_json")
    private val BG_ALPHA = floatPreferencesKey("bg_alpha")
    private val WIDGET_FONT = stringPreferencesKey("widget_font")
    private val THEME = stringPreferencesKey("theme")

    // Single-address keys from before multiple places; read once for migration.
    private val OLD_ADDRESS = stringPreferencesKey("address")
    private val OLD_QUEUE = stringPreferencesKey("queue")
    private val OLD_SCHEDULE = stringPreferencesKey("schedule_json")

    private val json = Json { ignoreUnknownKeys = true }
    private val placesSer = ListSerializer(Place.serializer())
    private val schedulesSer = MapSerializer(String.serializer(), Schedule.serializer())
    private val widgetsSer = MapSerializer(Int.serializer(), String.serializer())

    fun flow(ctx: Context): Flow<Settings> = ctx.store.data.map { p ->
        Settings(
            places = places(p),
            schedules = schedules(p),
            bgAlpha = p[BG_ALPHA] ?: 0f,
            widgetFont = p[WIDGET_FONT] ?: "system",
            theme = p[THEME] ?: "warm",
            widgetPlaces = p[WIDGET_PLACES]?.let { runCatching { json.decodeFromString(widgetsSer, it) }.getOrNull() }.orEmpty(),
        )
    }

    suspend fun get(ctx: Context): Settings = flow(ctx).first()

    private fun places(p: Preferences): List<Place> {
        p[PLACES]?.let { return runCatching { json.decodeFromString(placesSer, it) }.getOrNull().orEmpty().uniqueIds() }
        val q = p[OLD_QUEUE] ?: return emptyList()
        return listOf(Place("p0", p[OLD_ADDRESS].orEmpty().ifBlank { "Черга $q" }, q))
    }

    private fun schedules(p: Preferences): Map<String, Schedule> {
        p[SCHEDULES]?.let { return runCatching { json.decodeFromString(schedulesSer, it) }.getOrNull().orEmpty() }
        val old = p[OLD_SCHEDULE]?.let { runCatching { json.decodeFromString(Schedule.serializer(), it) }.getOrNull() }
        return old?.let { mapOf(it.queue to it) }.orEmpty()
    }

    /** Repairs duplicate ids (deterministically, so they're stable across reads) so one × never removes several. */
    private fun List<Place>.uniqueIds(): List<Place> {
        val seen = HashSet<String>()
        return mapIndexed { i, pl -> if (seen.add(pl.id)) pl else pl.copy(id = "${pl.id}_$i").also { seen.add(it.id) } }
    }

    private fun MutablePreferences.savePlaces(list: List<Place>) {
        this[PLACES] = json.encodeToString(placesSer, list)
        listOf(OLD_ADDRESS, OLD_QUEUE, OLD_SCHEDULE).forEach { remove(it) }
    }

    /** Adds a place unless the same label+queue is already saved. */
    suspend fun addPlace(ctx: Context, label: String, queue: String) = ctx.store.edit { p ->
        val list = places(p)
        if (list.any { it.label == label && it.queue == queue }) return@edit
        p.savePlaces(list + Place("p" + System.currentTimeMillis() + "_" + (1000..9999).random(), label, queue))
    }

    suspend fun removePlace(ctx: Context, id: String) = ctx.store.edit { p ->
        // Exactly one entry, even if an older version stored the same id twice.
        val all = places(p)
        val list = all.filterIndexed { i, _ -> i != all.indexOfFirst { it.id == id } }
        p.savePlaces(list)
        p[SCHEDULES] = json.encodeToString(schedulesSer, schedules(p).filterKeys { q -> list.any { it.queue == q } })
    }

    /** Replaces schedules with [fetched], keeping older ones only for queues that failed to fetch. */
    suspend fun setSchedules(ctx: Context, fetched: Map<String, Schedule>) = ctx.store.edit { p ->
        val queues = places(p).map { it.queue }.toSet()
        p[SCHEDULES] = json.encodeToString(schedulesSer, (schedules(p) + fetched).filterKeys { it in queues })
    }

    suspend fun setWidgetPlace(ctx: Context, appWidgetId: Int, placeId: String) = ctx.store.edit { p ->
        val map = p[WIDGET_PLACES]?.let { runCatching { json.decodeFromString(widgetsSer, it) }.getOrNull() }.orEmpty()
        p[WIDGET_PLACES] = json.encodeToString(widgetsSer, map + (appWidgetId to placeId))
    }

    suspend fun setBgAlpha(ctx: Context, alpha: Float) = ctx.store.edit { it[BG_ALPHA] = alpha }

    suspend fun setWidgetFont(ctx: Context, id: String) = ctx.store.edit { it[WIDGET_FONT] = id }

    suspend fun setTheme(ctx: Context, id: String) = ctx.store.edit { it[THEME] = id }
}
