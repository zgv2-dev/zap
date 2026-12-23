import Foundation

struct AddressRow: Sendable {
    let street: String
    let house: String
    let queue: String
    let notOff: String
    let normStreet: String
}

/// `queue` is empty when the address is never switched off by the hourly schedule.
struct AddressMatch: Identifiable, Hashable, Sendable {
    let label: String
    let queue: String

    var id: String { label + "|" + queue }
    var notSwitchedOff: Bool { queue.isEmpty }
}

/// Address → черга via zoe.com.ua's "Дізнатися свою чергу" Apps Script. One call returns the whole
/// table (~13k rows, ~1 MB): [street, house, queue, hours-not-switched-off, emergency-queue].
/// Downloaded fresh each time the app opens, kept in memory only, and searched on the device.
enum AddressBook {
    private static let script = URL(string:
        "https://script.google.com/macros/s/AKfycbwFgBo9W8JL_7FqghJ1hDiE-Fyxzs4GZJAq2xhTseOiv5ZnkusMKj0_g9R0DJKko19r/callback?nocache_id=1"
    )!

    /// Replicates google.script.run.getData(); the response is `)]}'` + [["op.exec",[0,"(json string)"]],...].
    static func load() async throws -> [AddressRow] {
        let body = try await Http.postForm(
            script,
            form: ["request": #"["getData","[]",null,[0],null,null,1,0]"#],
            headers: ["X-Same-Domain": "1"]
        )
        guard let start = body.firstIndex(of: "["),
              let outer = try JSONSerialization.jsonObject(with: Data(body[start...].utf8)) as? [Any],
              let op = outer.first as? [Any], op.count > 1,
              let payload = op[1] as? [Any], payload.count > 1,
              let tableJSON = payload[1] as? String,
              let table = try JSONSerialization.jsonObject(with: Data(tableJSON.utf8)) as? [Any]
        else { throw HttpError.badResponse("Не вдалося прочитати список адрес") }

        return table.compactMap { item -> AddressRow? in
            guard let cols = item as? [Any] else { return nil }
            func col(_ i: Int) -> String {
                guard i < cols.count else { return "" }
                switch cols[i] {
                case let s as String: return s
                case let n as NSNumber: return n.stringValue
                default: return ""
                }
            }
            let street = col(0)
            return AddressRow(street: street, house: col(1), queue: col(2).trimmingCharacters(in: .whitespaces),
                              notOff: col(3), normStreet: norm(street))
        }
    }

    static func search(_ rows: [AddressRow], query: String) -> [AddressMatch] {
        let tokens = norm(query).split(whereSeparator: { $0 == "," || $0.isWhitespace }).map(String.init)
        guard !tokens.isEmpty else { return [] }
        // The last token that starts with a digit is the house number; the rest describes the street.
        let houseIdx = tokens.lastIndex { $0.first?.isNumber == true }
        let house = houseIdx.map { tokens[$0] }
        let streetWords = tokens.indices
            .filter { $0 != houseIdx }
            .map { tokens[$0] }
            .filter { $0.count > 1 && !prefixes.contains($0) }
        guard !streetWords.isEmpty else { return [] }

        var seen = Set<AddressMatch>()
        var out: [AddressMatch] = []
        for r in rows where streetWords.allSatisfy({ r.normStreet.contains($0) }) {
            if let house, !houseMatches(r.house, house) { continue }
            let extra = (!r.queue.isEmpty && !r.notOff.isEmpty) ? " · не вимикається: \(r.notOff)" : ""
            let m = AddressMatch(label: "\(r.street), \(r.house)\(extra)", queue: r.queue)
            if seen.insert(m).inserted { out.append(m) }
            if out.count >= 50 { break }
        }
        return out
    }

    private static let prefixes: Set<String> = [
        "вул", "вулиця", "пр", "просп", "проспект", "бул", "бульвар", "пров", "провулок", "пл", "площа", "ш", "шосе",
    ]

    private static func norm(_ s: String) -> String {
        var out = ""
        out.reserveCapacity(s.count)
        for ch in s.lowercased() {
            switch ch {
            case "ʼ", "’", "'", "`", "\"": continue
            case "–", "—": out.append("-")
            case ".": out.append(" ")
            default: out.append(ch)
            }
        }
        return out
    }

    /// House fields look like "1|3|6Б", "7-13", "10 п.1–2", "24/Соборний 68".
    private static func houseMatches(_ field: String, _ house: String) -> Bool {
        let h = house.lowercased()
        let digits = h.prefix { $0.isASCII && $0.isNumber }
        let hNum = Int(digits)
        let hAllDigits = !h.isEmpty && digits.count == h.count
        for part in norm(field).split(whereSeparator: { $0 == "|" || $0 == "," || $0 == ";" }) {
            let p = part.trimmingCharacters(in: .whitespaces)
            let head = String(p.prefix { $0 != " " && $0 != "/" })
            if head == h { return true }
            if hAllDigits, let n = hNum {
                let ends = head.split(separator: "-", omittingEmptySubsequences: false).map { Int($0) }
                if ends.count == 2, let a = ends[0], let b = ends[1], a <= b, (a...b).contains(n) { return true }
            }
        }
        return false
    }
}
