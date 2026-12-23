package ua.zp.svitlo.data

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test
import java.time.LocalDate

/** Trimmed from the live zoe.com.ua/outage page of 2026-11-09 23:15 (newest article first). */
class ZoeParserTest {
    private val html = """
        <article id="post-3"><h2>10 ЛИСТОПАДА ПО ЗАПОРІЗЬКІЙ ОБЛАСТІ ДІЯТИМУТЬ ГПВ</h2><div class="content">
        <p>Години відсутності електропостачання по чергам (підчергам):</p>
        <p>3.2: 04:00 &#8211; 09:00, 13:00 &#8211; 18:00, 23:30 &#8211; 24:00<br />
        5.1: 10:00 &#8211; 15:00, 19:00 &#8211; 24:00</p>
        <p>За прогнозом 11 листопада з 00:00 до 24:00 ...</p></div></article>
        <article id="post-2"><h2>ОНОВЛЕНО ГПВ НА 9 ЛИСТОПАДА ПО ЗАПОРІЗЬКІЙ ОБЛАСТІ (оновлено 22:52)</h2><div class="content">
        <p>5.1: 08:30 &#8211; 13:30, 17:30 &#8211; 22:30</p></div></article>
        <article id="post-1"><h2>ОНОВЛЕНО ГПВ НА 9 ЛИСТОПАДА ПО ЗАПОРІЗЬКІЙ ОБЛАСТІ (оновлено 18:50)</h2><div class="content">
        <p>5.1: 00:00 &#8211; 24:00</p></div></article>
    """.trimIndent()

    private val nov9 = LocalDate.of(2026, 11, 9)
    private val nov10 = LocalDate.of(2026, 11, 10)

    @Test fun tomorrowIsParsed() {
        val days = ZoeParser.parse(html, listOf(nov9.minusDays(1), nov9, nov10))
        assertEquals(listOf("10:00" to "15:00", "19:00" to "24:00"), days[nov10]!!["5.1"])
        assertEquals(3, days[nov10]!!["3.2"]!!.size)
    }

    @Test fun newestUpdateWins() {
        val days = ZoeParser.parse(html, listOf(nov9))
        assertEquals(listOf("08:30" to "13:30", "17:30" to "22:30"), days[nov9]!!["5.1"])
        assertNull(days[nov10]) // not requested
    }

    @Test fun slotsFromIntervals() {
        val day = dayFromOff(nov10, listOf("10:00" to "15:00", "19:00" to "24:00"))
        assertEquals(Power.ON, day.slots[19])  // 09:30
        assertEquals(Power.OFF, day.slots[20]) // 10:00
        assertEquals(Power.ON, day.slots[30])  // 15:00
        assertEquals(Power.OFF, day.slots[47]) // 23:30
    }
}
