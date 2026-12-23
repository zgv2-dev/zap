import Foundation

/// The Svitlograph API (https://svitlograph.zgv2.dev), the apps' single data source. It collects schedules from
/// the official posts on zoe.com.ua at most once a minute, so zoe.com.ua isn't hit on every refresh.
enum Api {
    static let base = URL(string: "https://svitlograph.zgv2.dev/api/v1/")!
}

/// Yesterday, today and tomorrow (Kyiv) from `GET /api/v1/schedule?queue=…`.
/// The API lists only OFF intervals in 30-minute steps; everything else is ON.
enum ScheduleRepository {
    private struct ApiDay: Decodable {
        let date: String
        let queues: [String: [[String]]]
    }

    private struct ApiSchedule: Decodable {
        let days: [ApiDay]
    }

    static func fetchSchedule(queue: String, now: Date = Date()) async throws -> Schedule {
        var components = URLComponents(url: Api.base.appending(path: "schedule"), resolvingAgainstBaseURL: false)!
        components.queryItems = [URLQueryItem(name: "queue", value: queue)]
        let body = try await Http.get(components.url!)
        guard let api = try? JSONDecoder().decode(ApiSchedule.self, from: Data(body.utf8)) else {
            throw HttpError.badResponse("Не вдалося прочитати графік")
        }
        let days = api.days.map { d in
            toDay(d.date, off: (d.queues[queue] ?? []).compactMap { $0.count == 2 ? ($0[0], $0[1]) : nil })
        }
        guard !days.isEmpty else { throw HttpError.badResponse("Графік не знайдено") }
        return Schedule(queue: queue, days: days, fetchedAt: Date())
    }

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
