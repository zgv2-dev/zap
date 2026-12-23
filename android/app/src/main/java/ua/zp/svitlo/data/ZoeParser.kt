package ua.zp.svitlo.data

import java.time.LocalDate

/**
 * Parses the official posts on https://www.zoe.com.ua/outage/ (pure, no Android: unit-tested).
 * Articles are newest-first and a day can have several "ОНОВЛЕНО ГПВ НА 9 ЛИСТОПАДА" updates,
 * so the first article for a date wins.
 */
object ZoeParser {
    private val months = listOf("СІЧНЯ", "ЛЮТОГО", "БЕРЕЗНЯ", "КВІТНЯ", "ТРАВНЯ", "ЧЕРВНЯ",
        "ЛИПНЯ", "СЕРПНЯ", "ВЕРЕСНЯ", "ЖОВТНЯ", "ЛИСТОПАДА", "ГРУДНЯ")
    private val articleRe = Regex("""\x3Carticle[^>]*>.*?\x3Ch2[^>]*>(.*?)\x3C/h2>(.*?)\x3C/article>""", RegexOption.DOT_MATCHES_ALL)
    private val titleDateRe = Regex("""(\d{1,2})\s+(${months.joinToString("|")})""")
    private val lineRe = Regex("""^\s*(\d\.\d)\s*:\s*(.*)$""", RegexOption.MULTILINE)
    private val intervalRe = Regex("""(\d{1,2}:\d{2})\s*[–—-]\s*(\d{1,2}:\d{2})""")

    /** date → queue → OFF intervals, for the [dates] that have a post. */
    fun parse(html: String, dates: List<LocalDate>): Map<LocalDate, Map<String, List<Pair<String, String>>>> {
        val result = linkedMapOf<LocalDate, Map<String, List<Pair<String, String>>>>()
        for (m in articleRe.findAll(html)) {
            val title = m.groupValues[1].stripTags().uppercase()
            val dm = titleDateRe.find(title) ?: continue
            val date = dates.firstOrNull {
                it.dayOfMonth == dm.groupValues[1].toInt() && it.monthValue == months.indexOf(dm.groupValues[2]) + 1
            } ?: continue
            if (date in result) continue
            val text = m.groupValues[2].replace(Regex("\\x3Cbr\\s*/?>"), "\n").stripTags()
                .replace("&" + "#8211;", "–").replace("&" + "nbsp;", " ").replace(' ', ' ')
            val lines = lineRe.findAll(text).associate { it.groupValues[1] to it.groupValues[2] }
            if (lines.isEmpty()) continue
            result[date] = lines.mapValues { (_, v) -> intervalRe.findAll(v).map { it.groupValues[1] to it.groupValues[2] }.toList() }
        }
        return result
    }

    private fun String.stripTags() = replace(Regex("\\x3C[^>]+>"), "")
}
