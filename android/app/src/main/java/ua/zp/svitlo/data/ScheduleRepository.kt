package ua.zp.svitlo.data

import android.content.Context
import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json
import java.time.LocalDate

/**
 * Schedules come from the Svitlograph API (https://svitlograph.zgv2.dev/api/v1/schedule), which collects them from
 * the official posts on zoe.com.ua at most once a minute, so zoe.com.ua isn't hit on every
 * refresh. The API lists only OFF intervals in 30-minute steps; everything else is ON.
 */
object ScheduleRepository {
    private val json = Json { ignoreUnknownKeys = true }

    @Serializable private data class ApiDay(val date: String, val queues: Map<String, List<List<String>>> = emptyMap())
    @Serializable private data class ApiSchedule(val days: List<ApiDay> = emptyList())

    suspend fun findQueue(ctx: Context, address: String): List<AddressMatch> = AddressBook.search(ctx, address)

    /** One request for all [queues]: yesterday (the widget's timeline reaches 12 h back), today and tomorrow. */
    suspend fun fetchSchedules(queues: List<String>): Map<String, Schedule> {
        val api = json.decodeFromString(ApiSchedule.serializer(), Http.get("${Api.BASE}/v1/schedule"))
        val fetchedAt = System.currentTimeMillis()
        return queues.associateWith { q ->
            val days = api.days.map { d ->
                dayFromOff(LocalDate.parse(d.date), d.queues[q].orEmpty().mapNotNull { iv -> iv.takeIf { it.size == 2 }?.let { it[0] to it[1] } })
            }
            Schedule(queue = q, days = days, fetchedAtEpochMs = fetchedAt)
        }
    }
}
