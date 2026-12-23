package ua.zp.svitlo.data

import java.time.LocalDate

/** 48 slots, OFF inside the given "HH:mm"–"HH:mm" intervals, ON elsewhere. */
internal fun dayFromOff(date: LocalDate, off: List<Pair<String, String>>): DaySchedule {
    val slots = MutableList(48) { Power.ON }
    for ((s, e) in off) {
        val from = toSlot(s)
        val to = toSlot(e).let { if (it <= from) 48 else it } // "24:00" or start > end = until midnight
        for (i in from until to.coerceAtMost(48)) slots[i] = Power.OFF
    }
    return DaySchedule(date.toString(), slots)
}

private fun toSlot(hhmm: String): Int {
    val (h, m) = hhmm.trim().split(":").map(String::toInt)
    return (h * 2 + m / 30).coerceIn(0, 48)
}
