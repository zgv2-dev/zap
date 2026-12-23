package ua.zp.svitlo.data

import java.time.LocalDateTime
import java.time.ZonedDateTime

/** What the widget headline says: current state and when it changes next. */
data class NowStatus(
    val power: Power?,
    val changesAt: LocalDateTime?,
    val next: Power?,
) {
    /** "вимкнуть о 12:30" / "увімкнуть завтра о 05:00"; the live countdown is drawn next to it. */
    fun untilText(now: LocalDateTime): String? {
        val at = changesAt ?: return when (power) {
            Power.ON -> "відключень не заплановано"
            Power.OFF -> "до кінця графіка"
            else -> null
        }
        val verb = if (next == Power.ON) "увімкнуть" else "вимкнуть"
        val tomorrow = at.toLocalDate() == now.toLocalDate().plusDays(1)
        val time = when {
            tomorrow && at.hour == 0 && at.minute == 0 -> "опівночі"
            tomorrow -> "завтра о %02d:%02d".format(at.hour, at.minute)
            else -> "о %02d:%02d".format(at.hour, at.minute)
        }
        return "$verb $time"
    }
}

fun Schedule.statusAt(now: ZonedDateTime = ZonedDateTime.now(KYIV)): NowStatus {
    val today = day(now.toLocalDate()) ?: return NowStatus(null, null, null)
    val slot = slotOf(now.toLocalTime())
    val power = today.slots[slot]
    // Walk forward through today, then tomorrow (if published), to find the next change.
    val tomorrow = day(now.toLocalDate().plusDays(1))
    val sequence = today.slots.drop(slot + 1) + tomorrow?.slots.orEmpty()
    val idx = sequence.indexOfFirst { it != power }
    if (idx < 0) return NowStatus(power, null, null)
    val changeSlot = slot + 1 + idx
    val at = now.toLocalDate().atStartOfDay().plusMinutes(changeSlot * 30L)
    return NowStatus(power, at, sequence[idx])
}

fun NowStatus.changesAtEpochMs(): Long? = changesAt?.atZone(KYIV)?.toInstant()?.toEpochMilli()

/** Short headline tail: "до 18:00" / "до завтра 05:00" while on, "увімкнуть о 21:30" while off. */
fun NowStatus.shortUntil(now: LocalDateTime): String? {
    val at = changesAt ?: return untilText(now)
    if (power == Power.OFF) return untilText(now)
    val tomorrow = at.toLocalDate() != now.toLocalDate()
    return "до " + (if (tomorrow) "завтра " else "") + "%02d:%02d".format(at.hour, at.minute)
}
