import SwiftUI
import WidgetKit

/// Medium: big status, until-line with countdown, queue badge, the 00–24 day bar, today's remaining outages.
struct MediumFace: View {
    let schedule: Schedule
    let now: Date
    let palette: WidgetPalette

    var body: some View {
        let status = schedule.status(at: now)
        VStack(alignment: .leading, spacing: 0) {
            HStack(alignment: .top) {
                VStack(alignment: .leading, spacing: 2) {
                    Text(status.label)
                        .font(.system(size: 26, weight: .bold))
                        .foregroundStyle(palette.text)
                        .lineLimit(1)
                        .minimumScaleFactor(0.7)
                        .widgetAccentable()
                    UntilLine(status: status, now: now, palette: palette)
                }
                Spacer(minLength: 8)
                QueueBadge(queue: schedule.queue, palette: palette)
            }
            Spacer(minLength: 6)
            SegmentBar(runs: Runs.today(schedule, now: now), marker: Runs.nowMarker(now), height: 16, palette: palette)
            Spacer(minLength: 6)
            OffChips(intervals: schedule.remainingOffToday(now: now), palette: palette)
        }
    }
}

/// Small: bolt + badge, status, "до 07:00", a large light countdown, small day bar.
struct SmallFace: View {
    let schedule: Schedule
    let now: Date
    let palette: WidgetPalette

    var body: some View {
        let status = schedule.status(at: now)
        VStack(alignment: .leading, spacing: 0) {
            HStack(alignment: .top) {
                Image(systemName: status.symbol)
                    .font(.system(size: 20, weight: .semibold))
                    .foregroundStyle(status.power == .on ? palette.on : palette.dim)
                    .widgetAccentable()
                Spacer(minLength: 4)
                QueueBadge(queue: schedule.queue, palette: palette, size: 32)
            }
            Spacer(minLength: 4)
            Text(status.label)
                .font(.system(size: 18, weight: .bold))
                .foregroundStyle(palette.text)
                .lineLimit(1)
                .minimumScaleFactor(0.7)
            if let until = status.shortUntil(now: now) {
                Text(until).font(.system(size: 13, weight: .medium)).foregroundStyle(palette.dim).lineLimit(1)
                    .minimumScaleFactor(0.7)
            }
            if let at = status.changesAt, at > now {
                Text(timerInterval: now...at, countsDown: true)
                    .font(.system(size: 28, weight: .light).monospacedDigit())
                    .foregroundStyle(palette.text)
                    .lineLimit(1)
                    .minimumScaleFactor(0.6)
            }
            Spacer(minLength: 4)
            SegmentBar(runs: Runs.today(schedule, now: now), marker: Runs.nowMarker(now), height: 10, gap: 1.5, palette: palette)
        }
    }
}
