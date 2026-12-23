package ua.zp.svitlo.data

import kotlinx.serialization.Serializable
import java.time.LocalDate
import java.time.LocalTime
import java.time.ZoneId

val KYIV: ZoneId = ZoneId.of("Europe/Kyiv")

/** Power state for one half-hour slot. */
@Serializable
enum class Power { ON, OFF, MAYBE }

/** 48 half-hour slots, index 0 = 00:00–00:30 Kyiv time. */
@Serializable
data class DaySchedule(
    val date: String, // ISO yyyy-MM-dd
    val slots: List<Power>,
) {
    val localDate: LocalDate get() = LocalDate.parse(date)

    /** Merged runs of equal state, e.g. OFF 08:00–12:00. */
    fun intervals(): List<Interval> = buildList {
        var start = 0
        for (i in 1..slots.size) {
            if (i == slots.size || slots[i] != slots[start]) {
                add(Interval(slots[start], start, i))
                start = i
            }
        }
    }
}

data class Interval(val power: Power, val fromSlot: Int, val toSlot: Int) {
    val from: String get() = slotTime(fromSlot)
    val to: String get() = slotTime(toSlot)
}

fun slotTime(slot: Int): String = if (slot >= 48) "24:00" else "%02d:%02d".format(slot / 2, (slot % 2) * 30)

fun slotOf(time: LocalTime): Int = time.hour * 2 + time.minute / 30

@Serializable
data class Schedule(
    val queue: String,
    val days: List<DaySchedule>,
    val fetchedAtEpochMs: Long,
    val sourceUpdated: String? = null,
) {
    fun day(date: LocalDate): DaySchedule? = days.firstOrNull { it.date == date.toString() }
}
