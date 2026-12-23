import Foundation

/// Power state for one half-hour slot.
enum Power: String, Codable, Sendable {
    case on, off, maybe
}

/// All schedule maths happens on the Kyiv wall clock, whatever the phone's time zone is.
enum Kyiv {
    static let timeZone: TimeZone = TimeZone(identifier: "Europe/Kyiv")
        ?? TimeZone(identifier: "Europe/Kiev")
        ?? TimeZone(secondsFromGMT: 2 * 3600)!

    static let calendar: Calendar = {
        var c = Calendar(identifier: .gregorian)
        c.timeZone = timeZone
        c.locale = Locale(identifier: "uk_UA")
        return c
    }()

    /// "yyyy-MM-dd" of the Kyiv day that contains `date`.
    static func dayKey(_ date: Date) -> String {
        let c = calendar.dateComponents([.year, .month, .day], from: date)
        return String(format: "%04d-%02d-%02d", c.year ?? 0, c.month ?? 0, c.day ?? 0)
    }

    /// "dd.MM.yyyy" of the Kyiv day that contains `date` (the format the Google Sheet uses).
    static func dmy(_ date: Date) -> String {
        let c = calendar.dateComponents([.year, .month, .day], from: date)
        return String(format: "%02d.%02d.%04d", c.day ?? 0, c.month ?? 0, c.year ?? 0)
    }

    static func dayAndMonth(_ date: Date) -> (day: Int, month: Int) {
        let c = calendar.dateComponents([.month, .day], from: date)
        return (c.day ?? 0, c.month ?? 0)
    }

    static func startOfDay(_ date: Date) -> Date { calendar.startOfDay(for: date) }

    static func addDays(_ n: Int, to date: Date) -> Date {
        calendar.date(byAdding: .day, value: n, to: date) ?? date.addingTimeInterval(Double(n) * 86_400)
    }

    /// Start of half-hour `slot` counted from the Kyiv day that starts at `dayStart`.
    /// Slots past 47 roll over into the following days (48 = next midnight).
    static func date(dayStart: Date, slot: Int) -> Date {
        let dayOffset = slot / 48
        let s = slot % 48
        let day = dayOffset == 0 ? dayStart : startOfDay(addDays(dayOffset, to: dayStart))
        return calendar.date(bySettingHour: s / 2, minute: (s % 2) * 30, second: 0, of: day)
            ?? day.addingTimeInterval(Double(s) * 1800)
    }

    /// Index of the half-hour slot (0...47) that `date` falls into.
    static func slot(of date: Date) -> Int {
        let c = calendar.dateComponents([.hour, .minute], from: date)
        return min(47, max(0, (c.hour ?? 0) * 2 + (c.minute ?? 0) / 30))
    }

    static func minuteOfDay(_ date: Date) -> Int {
        let c = calendar.dateComponents([.hour, .minute], from: date)
        return (c.hour ?? 0) * 60 + (c.minute ?? 0)
    }

    static func hhmm(_ date: Date) -> String {
        let c = calendar.dateComponents([.hour, .minute], from: date)
        return String(format: "%02d:%02d", c.hour ?? 0, c.minute ?? 0)
    }
}

func slotTime(_ slot: Int) -> String {
    slot >= 48 ? "24:00" : String(format: "%02d:%02d", slot / 2, (slot % 2) * 30)
}

/// A run of equal power state, e.g. OFF 08:00–12:00.
struct Interval: Identifiable, Hashable, Sendable {
    let power: Power
    let fromSlot: Int
    let toSlot: Int

    var id: Int { fromSlot }
    var from: String { slotTime(fromSlot) }
    var to: String { slotTime(toSlot) }
}

/// 48 half-hour slots, index 0 = 00:00–00:30 Kyiv time.
struct DaySchedule: Hashable, Sendable {
    /// "yyyy-MM-dd"
    let date: String
    let slots: [Power]

    func intervals() -> [Interval] {
        guard !slots.isEmpty else { return [] }
        var out: [Interval] = []
        var start = 0
        for i in 1...slots.count where i == slots.count || slots[i] != slots[start] {
            out.append(Interval(power: slots[start], fromSlot: start, toSlot: i))
            start = i
        }
        return out
    }

    func offIntervals() -> [Interval] { intervals().filter { $0.power != .on } }
}

struct Schedule: Hashable, Sendable {
    let queue: String
    let days: [DaySchedule]
    let fetchedAt: Date

    func day(_ key: String) -> DaySchedule? { days.first { $0.date == key } }

    func today(_ now: Date) -> DaySchedule? { day(Kyiv.dayKey(now)) }

    func tomorrow(_ now: Date) -> DaySchedule? { day(Kyiv.dayKey(Kyiv.addDays(1, to: Kyiv.startOfDay(now)))) }
}

let allQueues: [String] = (1...6).flatMap { ["\($0).1", "\($0).2"] }

extension Kyiv {
    /// Kyiv midnight of a "yyyy-MM-dd" key.
    static func date(fromKey key: String) -> Date? {
        let p = key.split(separator: "-").compactMap { Int($0) }
        guard p.count == 3 else { return nil }
        return calendar.date(from: DateComponents(year: p[0], month: p[1], day: p[2]))
    }
}
