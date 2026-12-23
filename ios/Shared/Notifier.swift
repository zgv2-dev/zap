import Foundation
import UserNotifications

/// Local "outage in 15 minutes" alerts, rebuilt from every fresh schedule (app open and widget reload).
enum Notifier {
    static let lead: TimeInterval = 15 * 60
    private static let prefix = "outage-"

    /// Asks permission; false if the user declined.
    static func requestPermission() async -> Bool {
        (try? await UNUserNotificationCenter.current().requestAuthorization(options: [.alert, .sound])) ?? false
    }

    static func reschedule(_ schedule: Schedule?, now: Date = Date()) async {
        let center = UNUserNotificationCenter.current()
        let old = await center.pendingNotificationRequests().map(\.identifier).filter { $0.hasPrefix(prefix) }
        center.removePendingNotificationRequests(withIdentifiers: old)
        guard AppSettings.notify, let schedule else { return }
        for start in schedule.upcomingOutageStarts(after: now) {
            let fireAt = start.addingTimeInterval(-lead)
            // Already inside the 15 minutes: skip, or every reload would alert again.
            guard fireAt > now else { continue }
            let content = UNMutableNotificationContent()
            content.title = "Світло вимкнуть о \(Kyiv.hhmm(start))"
            content.body = "Через 15 хвилин, черга \(schedule.queue)."
            content.sound = .default
            let delay = fireAt.timeIntervalSince(now)
            let request = UNNotificationRequest(identifier: prefix + String(Int(start.timeIntervalSince1970)), content: content,
                                                trigger: UNTimeIntervalNotificationTrigger(timeInterval: delay, repeats: false))
            try? await center.add(request)
        }
    }
}
