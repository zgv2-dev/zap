package ua.zp.svitlo.data

import android.content.Context
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import kotlinx.serialization.json.*

/** [queue] is blank when the address is never switched off by the hourly schedule. */
data class AddressMatch(val label: String, val queue: String) {
    val notSwitchedOff get() = queue.isBlank()
}

/**
 * Address → queue via zoe.com.ua's "Дізнатися свою чергу" Apps Script. One call returns the whole
 * table (~13k rows, ~1 MB): [street, house, queue, hours-not-switched-off, emergency-queue].
 * Downloaded fresh on every search and filtered on the device.
 */
object AddressBook {
    private const val SCRIPT =
        "https://script.google.com/macros/s/AKfycbwFgBo9W8JL_7FqghJ1hDiE-Fyxzs4GZJAq2xhTseOiv5ZnkusMKj0_g9R0DJKko19r/callback?nocache_id=1"
    internal data class Row(val street: String, val house: String, val queue: String, val notOff: String)

    /** Always downloads a fresh table: it's only needed when the user searches. */
    private suspend fun load(): List<Row> = withContext(Dispatchers.Default) {
        Json.parseToJsonElement(download()).jsonArray.map { r ->
            val a = r.jsonArray.map { it.jsonPrimitive.contentOrNull.orEmpty() }
            Row(a.getOrElse(0) { "" }, a.getOrElse(1) { "" }, a.getOrElse(2) { "" }, a.getOrElse(3) { "" })
        }
    }

    /** Replicates google.script.run.getData(); response is `)]}'` + [["op.exec",[0,"(json string)"]],...]. */
    private suspend fun download(): String {
        val body = Http.postForm(
            SCRIPT,
            mapOf("request" to """["getData","[]",null,[0],null,null,1,0]"""),
            mapOf("X-Same-Domain" to "1"),
        )
        val outer = Json.parseToJsonElement(body.substringAfter('\n')).jsonArray
        return outer[0].jsonArray[1].jsonArray[1].jsonPrimitive.content
    }

    /** Whole table for autocomplete; kept in memory only by the caller (no disk cache). */
    suspend fun table(): AddressTable = AddressTable(load())

    suspend fun search(ctx: Context, query: String): List<AddressMatch> {
        val all = load()
        val tokens = norm(query).split(Regex("[\\s,]+")).filter { it.isNotBlank() }
        if (tokens.isEmpty()) return emptyList()
        // Last token that starts with a digit is the house number; the rest describes the street.
        val houseIdx = tokens.indexOfLast { it.first().isDigit() }
        val house = tokens.getOrNull(houseIdx)
        val streetWords = tokens.filterIndexed { i, _ -> i != houseIdx }.filter { it.length > 1 && it !in PREFIXES }
        if (streetWords.isEmpty()) return emptyList()

        val onStreet = all.filter { r -> norm(r.street).let { s -> streetWords.all { it in s } } }
        val hits = if (house != null) onStreet.filter { houseMatches(it.house, house) } else onStreet
        // Blank queue = this address isn't switched off by the hourly schedule; still shown to the user.
        return hits.take(50).map { r ->
            val extra = if (r.queue.isNotBlank() && r.notOff.isNotBlank()) " · не вимикається: ${r.notOff}" else ""
            AddressMatch("${r.street}, ${r.house}$extra", r.queue.trim())
        }.distinct()
    }

    internal val PREFIXES = setOf("вул", "вулиця", "пр", "пр-т", "пр-кт", "просп", "проспект", "бул", "бульвар", "пров", "провулок", "пл", "площа", "ш", "шосе")

    internal fun norm(s: String) = s.lowercase()
        .replace(Regex("[ʼ’'`\"]"), "")
        .replace('–', '-').replace('—', '-')
        .replace(".", " ")

    /** House fields look like "1|3|6Б", "7-13", "10 п.1–2", "24/Соборний 68". */
    private fun houseMatches(field: String, house: String): Boolean {
        val h = house.lowercase()
        val hNum = h.takeWhile(Char::isDigit).toIntOrNull()
        return norm(field).split('|', ',', ';').any { part ->
            val p = part.trim()
            val head = p.substringBefore(' ').substringBefore('/')
            if (head == h) return@any true
            val range = Regex("^(\\d+)-(\\d+)$").find(head)
            if (range != null && hNum != null && h.all(Char::isDigit)) {
                val (a, b) = range.destructured
                return@any hNum in a.toInt()..b.toInt()
            }
            false
        }
    }
}

data class House(val number: String, val match: AddressMatch)

/** Street → house autocomplete over the zoe table. */
class AddressTable internal constructor(private val rows: List<AddressBook.Row>) {
    private val streets: List<Pair<String, List<String>>> = rows.map { it.street }.distinct().filter { it.isNotBlank() }
        .map { it to AddressBook.norm(it).split(Regex("[\\s,]+")).filter(String::isNotBlank) }

    /** Up to [limit] streets containing every typed word; streets where a word starts with the query rank first. */
    fun streets(query: String, limit: Int = 8): List<String> {
        val q = AddressBook.norm(query).split(Regex("[\\s,]+")).filter { it.isNotBlank() && it !in AddressBook.PREFIXES }
        if (q.joinToString("").length < 2) return emptyList()
        return streets.filter { (_, words) -> q.all { t -> words.any { t in it } } }
            .sortedWith(compareBy({ (_, words) -> if (q.all { t -> words.any { it.startsWith(t) } }) 0 else 1 }, { it.first }))
            .take(limit).map { it.first }
    }

    /** House numbers of [street] starting with [query], natural order (1, 2, 2А, 10). */
    fun houses(street: String, query: String): List<House> {
        val q = query.trim().lowercase()
        return rows.filter { it.street == street }.flatMap { r ->
            r.house.split('|', ',', ';').map { it.trim() }.filter { it.isNotBlank() }.map { n ->
                val extra = if (r.queue.isNotBlank() && r.notOff.isNotBlank()) " · не вимикається: ${r.notOff}" else ""
                House(n, AddressMatch("$street, $n$extra", r.queue.trim()))
            }
        }.filter { it.number.lowercase().startsWith(q) }
            .distinctBy { it.number }
            .sortedWith(compareBy({ it.number.takeWhile(Char::isDigit).toIntOrNull() ?: Int.MAX_VALUE }, { it.number }))
    }
}
