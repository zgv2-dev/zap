import SwiftUI
import WidgetKit

/// The черга in a peach rounded square.
struct QueueBadge: View {
    let queue: String
    let palette: WidgetPalette
    var size: CGFloat = 40

    var body: some View {
        Text(queue)
            .font(.system(size: size * 0.42, weight: .heavy, design: .rounded).monospacedDigit())
            .foregroundStyle(palette.badgeText)
            .frame(width: size, height: size)
            .background(RoundedRectangle(cornerRadius: size * 0.3, style: .continuous).fill(palette.badge).widgetAccentable())
            .accessibilityLabel("черга \(queue)")
    }
}

/// "Без світла" + rose chips with outage ranges.
struct OffChips: View {
    let intervals: [Interval]
    let palette: WidgetPalette
    var limit = 3

    var body: some View {
        HStack(spacing: 5) {
            Text(intervals.isEmpty ? "Сьогодні більше без відключень" : "Без світла")
                .font(.system(size: 11, weight: .semibold))
                .foregroundStyle(palette.dim)
                .lineLimit(1)
            ForEach(intervals.prefix(limit)) { iv in
                Chip(text: "\(iv.from)–\(iv.to)", palette: palette)
            }
        }
    }
}

struct Chip: View {
    let text: String
    let palette: WidgetPalette

    var body: some View {
        Text(text)
            .font(.system(size: 12, weight: .bold).monospacedDigit())
            .foregroundStyle(palette.chipText)
            .lineLimit(1)
            .fixedSize()
            .padding(.horizontal, 8)
            .padding(.vertical, 3)
            .background(Capsule().fill(palette.chip))
    }
}

/// "до 07:00 · ще 3:40:09", countdown ticking live.
struct UntilLine: View {
    let status: NowStatus
    let now: Date
    let palette: WidgetPalette
    var countdown = true

    var body: some View {
        HStack(spacing: 0) {
            if let until = status.shortUntil(now: now) { Text(until) }
            if countdown, let at = status.changesAt, at > now {
                Text(" · ще ")
                Text(timerInterval: now...at, countsDown: true).monospacedDigit()
            }
        }
        .font(.system(size: 14, weight: .medium))
        .foregroundStyle(palette.dim)
        .lineLimit(1)
        .minimumScaleFactor(0.8)
    }
}

/// Shown instead of the schedule: no address yet, loading, or a fetch error.
struct WidgetMessage: View {
    let text: String
    let palette: WidgetPalette

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            ZBolt().fill(Zap.zMark).frame(width: 24 * 112 / 132, height: 24).widgetAccentable()
            Text(text).font(.system(size: 15, weight: .semibold)).foregroundStyle(palette.text).lineLimit(4)
            Spacer(minLength: 0)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}
