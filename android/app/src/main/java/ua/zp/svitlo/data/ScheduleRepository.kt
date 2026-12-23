package ua.zp.svitlo.data

import android.content.Context
import java.time.LocalDate

/**
 * Schedules come straight from the official posts on https://www.zoe.com.ua/outage/ (no official API
 * exists), fetched by the phone at its own intervals. The posts list only OFF intervals in 30-minute
 * steps; everything else is ON.
 */
object ScheduleRepository {
    private const val ZOE = "https://www.zoe.com.ua/outage/"

    suspend fun findQueue(ctx: Context, address: String): List<AddressMatch> = AddressBook.search(ctx, address)

    /** One download for all [queues]: yesterday (the widget's timeline reaches 12 h back), today and tomorrow. */
    suspend fun fetchSchedules(queues: List<String>): Map<String, Schedule> {
        val today = LocalDate.now(KYIV)
        val dates = listOf(today.minusDays(1), today, today.plusDays(1))
        val zoe = ZoeParser.parse(Http.get(ZOE), dates)
        val fetchedAt = System.currentTimeMillis()
        return queues.associateWith { q ->
            val days = dates.mapNotNull { d -> zoe[d]?.let { dayFromOff(d, it[q].orEmpty()) } }
            Schedule(queue = q, days = days, fetchedAtEpochMs = fetchedAt)
        }
    }
}
