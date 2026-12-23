import SwiftUI

/// "Сьогодні · вт, 22 грудня", a full-day 00–24 bar with ticks and the outage ranges as rose chips.
struct DayRow: View {
    let title: String
    let date: Date
    let day: DaySchedule?
    var nowMinute: Int?

    private static let dateFormat: DateFormatter = {
        let f = DateFormatter()
        f.locale = Locale(identifier: "uk_UA")
        f.timeZone = Kyiv.timeZone
        f.dateFormat = "EEE, d MMMM"
        return f
    }()

    var body: some View {
        let palette = WidgetPalette.of(.card)
        VStack(alignment: .leading, spacing: 8) {
            HStack {
                Text(title).font(.headline)
                Spacer()
                Text(Self.dateFormat.string(from: date)).font(.subheadline).foregroundStyle(.secondary)
            }
            if let day {
                SegmentBar(runs: Runs.day(day), marker: nowMinute.map { Double($0) / 1440 }, height: 22, gap: 3,
                           palette: palette)
                ticks
                let off = day.offIntervals()
                if off.isEmpty {
                    Text("Відключень немає").font(.subheadline).foregroundStyle(.secondary)
                } else {
                    FlowLayout {
                        ForEach(off) { Chip(text: "\($0.from)–\($0.to)", palette: palette) }
                    }
                }
            } else {
                Text("Графік ще не опубліковано").font(.subheadline).foregroundStyle(.secondary)
            }
        }
        .padding(.vertical, 6)
        .accessibilityElement(children: .combine)
    }

    private var ticks: some View {
        HStack(spacing: 0) {
            ForEach(Array(["00", "06", "12", "18", "24"].enumerated()), id: \.offset) { i, t in
                if i > 0 { Spacer(minLength: 0) }
                Text(t)
            }
        }
        .font(.caption2.weight(.medium).monospacedDigit())
        .foregroundStyle(.secondary)
        .padding(.top, -4)
    }
}
