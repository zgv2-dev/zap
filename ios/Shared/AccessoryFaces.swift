import SwiftUI
import WidgetKit

/// Lock Screen ring: share of the current on/off period still left, remaining time and a bolt inside.
struct CircularFace: View {
    let schedule: Schedule
    let now: Date

    var body: some View {
        let status = schedule.status(at: now)
        if let since = status.since, let at = status.changesAt, at > now, since < now {
            let left = at.timeIntervalSince(now) / at.timeIntervalSince(since)
            Gauge(value: left) {
                EmptyView()
            } currentValueLabel: {
                VStack(spacing: 0) {
                    Image(systemName: status.symbol).font(.system(size: 11, weight: .semibold)).widgetAccentable()
                    Text(timerInterval: now...at, countsDown: true)
                        .font(.system(size: 11, weight: .semibold).monospacedDigit())
                        .multilineTextAlignment(.center)
                        .lineLimit(1)
                        .minimumScaleFactor(0.5)
                        .frame(maxWidth: 40)
                }
            }
            .gaugeStyle(.accessoryCircularCapacity)
        } else {
            Image(systemName: status.symbol).font(.system(size: 20, weight: .semibold)).widgetAccentable()
        }
    }
}

/// "⚡ Світло є · 5.1", "вимкнуть о 07:00", thin day bar.
struct RectangularFace: View {
    let schedule: Schedule
    let now: Date

    var body: some View {
        let status = schedule.status(at: now)
        let p = WidgetPalette.of(.none)
        VStack(alignment: .leading, spacing: 1) {
            HStack(spacing: 4) {
                Image(systemName: status.symbol)
                Text("\(status.shortLabel) · \(schedule.queue)").lineLimit(1)
            }
            .font(.system(size: 15, weight: .bold))
            .widgetAccentable()
            if let until = status.untilText(now: now) {
                Text(until).font(.system(size: 13, weight: .medium)).lineLimit(1).minimumScaleFactor(0.8)
            }
            SegmentBar(runs: Runs.today(schedule, now: now), marker: Runs.nowMarker(now), height: 6, gap: 1.5, palette: p)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}

/// "⚡ до 07:00".
struct InlineFace: View {
    let schedule: Schedule
    let now: Date

    var body: some View {
        let status = schedule.status(at: now)
        Label(status.shortUntil(now: now) ?? status.shortLabel, systemImage: status.symbol)
    }
}
