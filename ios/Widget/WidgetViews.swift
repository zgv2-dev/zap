import SwiftUI
import WidgetKit

struct ScheduleWidgetView: View {
    @Environment(\.widgetFamily) private var family
    let entry: ScheduleEntry

    var body: some View {
        let palette = WidgetPalette.of(entry.background)
        content(palette)
            .containerBackground(for: .widget) {
                switch family {
                case .accessoryCircular: AccessoryWidgetBackground()
                case .systemSmall, .systemMedium: palette.background ?? Color.clear
                default: Color.clear
                }
            }
    }

    @ViewBuilder
    private func content(_ palette: WidgetPalette) -> some View {
        if let schedule = entry.schedule, entry.queue != nil {
            WidgetFace(family: family, schedule: schedule, now: entry.date, palette: palette)
        } else {
            let text = entry.queue == nil ? "Вкажіть адресу в застосунку Світлограф" : (entry.error ?? "Завантаження графіка…")
            switch family {
            case .accessoryInline: Text(entry.queue == nil ? "Вкажіть адресу" : "Немає даних")
            case .accessoryCircular: Image(systemName: "bolt.badge.clock")
            case .accessoryRectangular: Text(text).font(.caption).lineLimit(3)
            default: WidgetMessage(text: text, palette: palette)
            }
        }
    }
}

#Preview(as: .systemMedium) { ScheduleWidget() } timeline: { ScheduleEntry.sample() }
#Preview(as: .systemSmall) { ScheduleWidget() } timeline: { ScheduleEntry.sample() }
#Preview(as: .accessoryRectangular) { ScheduleWidget() } timeline: { ScheduleEntry.sample() }
#Preview(as: .accessoryCircular) { ScheduleWidget() } timeline: { ScheduleEntry.sample() }
