import Foundation

/// Schedules come straight from the official posts on https://www.zoe.com.ua/outage/ (HTML), fetched
/// fresh every time; nothing is cached. They list only OFF intervals in 30-minute steps; everything else is ON.
enum ScheduleRepository {
    private static let zoeURL = URL(string: "https://www.zoe.com.ua/outage/")!

    static func fetchSchedule(queue: String, now: Date = Date()) async throws -> Schedule {
        let today = Kyiv.startOfDay(now)
        let dates = [today, Kyiv.addDays(1, to: today)]

        let days = try await fromZoe(queue: queue, dates: dates)
        return Schedule(queue: queue, days: days.sorted { $0.date < $1.date }, fetchedAt: Date())
    }

    // MARK: - zoe.com.ua HTML

    private static let months = ["СІЧНЯ", "ЛЮТОГО", "БЕРЕЗНЯ", "КВІТНЯ", "ТРАВНЯ", "ЧЕРВНЯ",
                                 "ЛИПНЯ", "СЕРПНЯ", "ВЕРЕСНЯ", "ЖОВТНЯ", "ЛИСТОПАДА", "ГРУДНЯ"]
    private static let articleRe = Rx(#"<article[^>]*>.*?<h2[^>]*>(.*?)</h2>(.*?)</article>"#, [.dotMatchesLineSeparators, .caseInsensitive])
    private static let titleDateRe = Rx(#"(\d{1,2})\s+("# + months.joined(separator: "|") + ")")
    private static let lineRe = Rx(#"^[ \t]*(\d\.\d)[ \t]*:[ \t]*(.*)$"#, [.anchorsMatchLines])
    private static let intervalRe = Rx(#"(\d{1,2}:\d{2})\s*[–—-]\s*(\d{1,2}:\d{2})"#)
    private static let brRe = Rx(#"<br\s*/?>|</p>"#, [.caseInsensitive])
    private static let tagRe = Rx(#"<[^>]+>"#)

    private static func fromZoe(queue: String, dates: [Date]) async throws -> [DaySchedule] {
        let html = try await Http.get(zoeURL)
        var result: [String: DaySchedule] = [:]
        for m in articleRe.matches(in: html) {
            let title = stripTags(m[1]).uppercased()
            guard let dm = titleDateRe.firstMatch(in: title),
                  let dayNum = Int(dm[1]),
                  let monthIdx = months.firstIndex(of: dm[2]),
                  let date = dates.first(where: {
                      let dm = Kyiv.dayAndMonth($0)
                      return dm.day == dayNum && dm.month == monthIdx + 1
                  })
            else { continue }
            let key = Kyiv.dayKey(date)
            if result[key] != nil { continue } // articles are newest-first: keep the latest update

            let text = decodeEntities(stripTags(brRe.replace(in: m[2], with: "\n")))
            var lines: [String: String] = [:]
            for l in lineRe.matches(in: text) { lines[l[1]] = l[2] }
            if lines.isEmpty { continue }
            let off = intervalRe.matches(in: lines[queue] ?? "").map { ($0[1], $0[2]) }
            result[key] = toDay(key, off: off)
        }
        if result.isEmpty { throw HttpError.badResponse("Графік не знайдено на zoe.com.ua") }
        return Array(result.values)
    }

    private static func stripTags(_ s: String) -> String { tagRe.replace(in: s, with: "") }

    private static func decodeEntities(_ s: String) -> String {
        s.replacingOccurrences(of: "&#8211;", with: "–")
            .replacingOccurrences(of: "&#8212;", with: "—")
            .replacingOccurrences(of: "&ndash;", with: "–")
            .replacingOccurrences(of: "&mdash;", with: "—")
            .replacingOccurrences(of: "&nbsp;", with: " ")
            .replacingOccurrences(of: "&amp;", with: "&")
            .replacingOccurrences(of: "\u{00A0}", with: " ")
            .replacingOccurrences(of: "\r", with: "")
    }

    // MARK: - shared

    private static func toDay(_ key: String, off: [(String, String)]) -> DaySchedule {
        var slots = Array(repeating: Power.on, count: 48)
        for (s, e) in off {
            guard let from = toSlot(s), var to = toSlot(e) else { continue }
            if to <= from { to = 48 } // "24:00" or start > end = until midnight
            for i in from..<min(to, 48) { slots[i] = .off }
        }
        return DaySchedule(date: key, slots: slots)
    }

    private static func toSlot(_ hhmm: String) -> Int? {
        let p = hhmm.trimmingCharacters(in: .whitespaces).split(separator: ":").compactMap { Int($0) }
        guard p.count == 2 else { return nil }
        return min(48, max(0, p[0] * 2 + p[1] / 30))
    }
}

/// Small NSRegularExpression wrapper. Each match is returned as its capture groups ([0] = whole match, "" if a group didn't take part).
struct Rx: @unchecked Sendable {
    private let re: NSRegularExpression

    init(_ pattern: String, _ options: NSRegularExpression.Options = []) {
        // Patterns are compile-time constants; a bad one is a programming error.
        re = try! NSRegularExpression(pattern: pattern, options: options)
    }

    func matches(in s: String) -> [[String]] {
        let ns = s as NSString
        return re.matches(in: s, range: NSRange(location: 0, length: ns.length)).map { m in
            (0..<m.numberOfRanges).map { i in
                let r = m.range(at: i)
                return r.location == NSNotFound ? "" : ns.substring(with: r)
            }
        }
    }

    func firstMatch(in s: String) -> [String]? { matches(in: s).first }

    func replace(in s: String, with template: String) -> String {
        re.stringByReplacingMatches(in: s, range: NSRange(location: 0, length: (s as NSString).length), withTemplate: template)
    }
}
