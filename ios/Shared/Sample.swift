import Foundation

extension Schedule {
    /// Placeholder for the widget gallery and the in-app preview before an address is chosen.
    static func sample(_ now: Date = Date()) -> Schedule {
        let start = Kyiv.startOfDay(now)
        func day(_ d: Date, off: [Range<Int>]) -> DaySchedule {
            var slots = Array(repeating: Power.on, count: 48)
            for r in off { for i in r { slots[i] = .off } }
            return DaySchedule(date: Kyiv.dayKey(d), slots: slots)
        }
        return Schedule(queue: "5.1",
                        days: [day(start, off: [2..<10, 14..<22, 36..<42]), day(Kyiv.addDays(1, to: start), off: [8..<16, 30..<36])],
                        fetchedAt: now)
    }
}
