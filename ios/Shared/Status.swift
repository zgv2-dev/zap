import Foundation

/// What the widget headline says: the current state, when it started and when it changes next.
struct NowStatus: Sendable {
    let power: Power?
    /// Start of the current on/off period (today's midnight at the earliest).
    let since: Date?
    let changesAt: Date?
    let next: Power?

    var label: String {
        switch power {
        case .on: "Світло є"
        case .off: "Світла немає"
        case .maybe: "Можливе відключення"
        case nil: "Немає графіка"
        }
    }

    var shortLabel: String {
        switch power {
        case .on: "Світло є"
        case .off: "Без світла"
        case .maybe: "Можливе"
        case nil: "Немає графіка"
        }
    }

    var symbol: String {
        switch power {
        case .on: "bolt.fill"
        case .off: "bolt.slash.fill"
        case .maybe: "bolt.trianglebadge.exclamationmark.fill"
        case nil: "questionmark"
        }
    }

    /// "вимкнуть о 12:30" / "увімкнуть завтра о 05:00".
    func untilText(now: Date) -> String? {
        guard let at = changesAt else {
            switch power {
            case .on: return "відключень не заплановано"
            case .off: return "до кінця графіка"
            default: return nil
            }
        }
        let verb = next == .on ? "увімкнуть" : "вимкнуть"
        return "\(verb) \(when(at, now: now))"
    }

    /// Short headline tail: "до 18:00" / "до завтра 05:00" while on, "увімкнуть о 21:30" while off.
    func shortUntil(now: Date) -> String? {
        guard let at = changesAt, power != .off else { return untilText(now: now) }
        let tomorrow = Kyiv.dayKey(at) != Kyiv.dayKey(now)
        return "до " + (tomorrow ? "завтра " : "") + Kyiv.hhmm(at)
    }

    private func when(_ at: Date, now: Date) -> String {
        let time = Kyiv.hhmm(at)
        guard Kyiv.dayKey(at) != Kyiv.dayKey(now) else { return "о \(time)" }
        return time == "00:00" ? "опівночі" : "завтра о \(time)"
    }
}

extension Schedule {
    func status(at now: Date) -> NowStatus {
        guard let today = today(now), today.slots.count == 48 else {
            return NowStatus(power: nil, since: nil, changesAt: nil, next: nil)
        }
        let dayStart = Kyiv.startOfDay(now)
        let slot = Kyiv.slot(of: now)
        let power = today.slots[slot]
        var first = slot
        while first > 0, today.slots[first - 1] == power { first -= 1 }
        let since = Kyiv.date(dayStart: dayStart, slot: first)
        // Walk forward through the rest of today, then tomorrow (if published), to find the next change.
        let rest = Array(today.slots[(slot + 1)...]) + (tomorrow(now)?.slots ?? [])
        guard let idx = rest.firstIndex(where: { $0 != power }) else {
            return NowStatus(power: power, since: since, changesAt: nil, next: nil)
        }
        let at = Kyiv.date(dayStart: dayStart, slot: slot + 1 + idx)
        return NowStatus(power: power, since: since, changesAt: at, next: rest[idx])
    }

    /// Outages still ahead today (or in progress).
    func remainingOffToday(now: Date) -> [Interval] {
        let minute = Kyiv.minuteOfDay(now)
        return today(now)?.offIntervals().filter { $0.toSlot * 30 > minute } ?? []
    }

    /// Start times of every future outage in today + tomorrow (an off/maybe run that follows "on").
    func upcomingOutageStarts(after now: Date) -> [Date] {
        days.enumerated().flatMap { i, day -> [Date] in
            guard let date = Kyiv.date(fromKey: day.date) else { return [] }
            // A midnight start continues yesterday's outage when yesterday ended without power.
            let continues = i > 0 && days[i - 1].slots.last == .off
            return day.intervals().filter { $0.power == .off && !($0.fromSlot == 0 && continues) }
                .map { Kyiv.date(dayStart: date, slot: $0.fromSlot) }
        }
        .filter { $0 > now }
    }
}
