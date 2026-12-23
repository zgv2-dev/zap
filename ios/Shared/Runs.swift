import Foundation

/// One piece of a bar, in minutes from the bar's start; `power` nil = no schedule published yet.
struct Run: Hashable, Sendable {
    let from: Int
    let to: Int
    let power: Power?
}

enum Runs {
    static let window = 24 * 60

    /// Today 00–24 in Kyiv, the bar the widgets show; nothing published yet = one empty run.
    static func today(_ schedule: Schedule, now: Date) -> [Run] {
        schedule.day(Kyiv.dayKey(now)).map(day) ?? [Run(from: 0, to: window, power: nil)]
    }

    /// Where the "now" line sits on a 00–24 bar (0…1).
    static func nowMarker(_ now: Date) -> Double { Double(Kyiv.minuteOfDay(now)) / Double(window) }

    /// A whole day 00–24.
    static func day(_ day: DaySchedule) -> [Run] {
        day.intervals().map { Run(from: $0.fromSlot * 30, to: $0.toSlot * 30, power: $0.power) }
    }
}

extension Array {
    subscript(safe i: Int) -> Element? { indices.contains(i) ? self[i] : nil }
}
