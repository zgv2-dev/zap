import SwiftUI
import WidgetKit

@main
struct SvitloWidgetBundle: WidgetBundle {
    var body: some Widget {
        ScheduleWidget()
    }
}

struct ScheduleWidget: Widget {
    var body: some WidgetConfiguration {
        StaticConfiguration(kind: "ScheduleWidget", provider: Provider()) { entry in
            ScheduleWidgetView(entry: entry)
        }
        .configurationDisplayName("Світлограф")
        .description("Чи є світло зараз і коли його вимкнуть або увімкнуть.")
        .supportedFamilies([.systemSmall, .systemMedium, .accessoryRectangular, .accessoryCircular, .accessoryInline])
    }
}

struct ScheduleEntry: TimelineEntry {
    let date: Date
    let queue: String?
    let schedule: Schedule?
    let error: String?
    var background: WidgetBackground = AppSettings.background

    static func sample(_ date: Date = Date()) -> ScheduleEntry {
        ScheduleEntry(date: date, queue: "5.1", schedule: .sample(date), error: nil)
    }
}

struct Provider: TimelineProvider {
    /// iOS caps a widget at roughly 40–70 reloads a day, so 30 minutes is about as fresh as it reliably
    /// gets; opening the app refreshes it immediately.
    private let refreshInterval: TimeInterval = 30 * 60
    private let retryInterval: TimeInterval = 15 * 60

    func placeholder(in context: Context) -> ScheduleEntry { .sample() }

    func getSnapshot(in context: Context, completion: @escaping (ScheduleEntry) -> Void) {
        guard !context.isPreview else { return completion(.sample()) }
        Task { completion(await makeTimeline(now: Date()).entries.first ?? .sample()) }
    }

    func getTimeline(in context: Context, completion: @escaping (Timeline<ScheduleEntry>) -> Void) {
        Task { completion(await makeTimeline(now: Date())) }
    }

    /// Fetches a fresh schedule (no cache), then lays out entries every 15 minutes and at each switch
    /// so the bar slides and the headline flips on time between fetches.
    private func makeTimeline(now: Date) async -> Timeline<ScheduleEntry> {
        guard let queue = AppSettings.queue else {
            // The app reloads all timelines when an address is chosen.
            return Timeline(entries: [ScheduleEntry(date: now, queue: nil, schedule: nil, error: nil)], policy: .never)
        }
        do {
            let schedule = try await ScheduleRepository.fetchSchedule(queue: queue, now: now)
            await Notifier.reschedule(schedule, now: now)
            let quarter = 15.0 * 60
            let firstTick = (now.timeIntervalSince1970 / quarter).rounded(.up) * quarter
            var dates = (0..<48).map { Date(timeIntervalSince1970: firstTick + Double($0) * quarter) }
            var t = now
            while let at = schedule.status(at: t).changesAt, at < now.addingTimeInterval(12 * 3600) {
                dates.append(at)
                t = at
            }
            let entries = ([now] + Set(dates).filter { $0 > now }.sorted())
                .map { ScheduleEntry(date: $0, queue: queue, schedule: schedule, error: nil) }
            return Timeline(entries: entries, policy: .after(now.addingTimeInterval(refreshInterval)))
        } catch {
            let entry = ScheduleEntry(date: now, queue: queue, schedule: nil, error: "Не вдалося завантажити графік")
            return Timeline(entries: [entry], policy: .after(now.addingTimeInterval(retryInterval)))
        }
    }
}
