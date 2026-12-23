import Foundation
import UIKit
import WidgetKit

@MainActor
final class AppModel: ObservableObject {
    @Published var query = "" {
        didSet { if query != oldValue { updateMatches() } }
    }
    @Published private(set) var matches: [AddressMatch] = []
    @Published private(set) var loadingAddresses = false
    @Published private(set) var addressMessage: String?

    @Published private(set) var queue: String? = AppSettings.queue
    @Published private(set) var address: String = AppSettings.address
    @Published private(set) var schedule: Schedule?
    @Published private(set) var scheduleError: String?
    @Published private(set) var loadingSchedule = false

    @Published var background: WidgetBackground = AppSettings.background {
        didSet {
            AppSettings.background = background
            WidgetCenter.shared.reloadAllTimelines()
        }
    }
    @Published var theme: ZapTheme = AppSettings.theme {
        didSet {
            guard theme != oldValue else { return }
            AppSettings.theme = theme
            WidgetCenter.shared.reloadAllTimelines()
            // iOS shows its own "icon changed" alert; nothing to do if the switch fails.
            if UIApplication.shared.supportsAlternateIcons {
                UIApplication.shared.setAlternateIconName(theme.iconName) { _ in }
            }
        }
    }
    @Published private(set) var notify = AppSettings.notify
    @Published var notifyMessage: String?

    /// Address table: downloaded on each app launch, in memory only.
    private var rows: [AddressRow]?

    func start() async {
        Task { await loadAddresses() }
        await refreshSchedule()
    }

    func loadAddresses() async {
        guard rows == nil, !loadingAddresses else { return }
        loadingAddresses = true
        addressMessage = nil
        do {
            rows = try await AddressBook.load()
            updateMatches()
        } catch {
            addressMessage = "Не вдалося завантажити список адрес: \(error.localizedDescription)"
        }
        loadingAddresses = false
    }

    func submitSearch() {
        if rows == nil {
            Task { await loadAddresses() }
        } else {
            updateMatches()
            if matches.count == 1, let m = matches.first, !m.notSwitchedOff { choose(m) }
        }
    }

    private func updateMatches() {
        let q = query.trimmingCharacters(in: .whitespacesAndNewlines)
        guard let rows, q.count >= 2 else {
            matches = []
            if rows != nil { addressMessage = nil }
            return
        }
        matches = AddressBook.search(rows, query: q)
        addressMessage = matches.isEmpty && q.contains(where: \.isNumber)
            ? "Адресу не знайдено. Спробуйте інакше або оберіть чергу вручну."
            : nil
    }

    func choose(_ m: AddressMatch) {
        guard !m.notSwitchedOff else { return }
        setQueue(m.queue, address: m.label)
        query = ""
    }

    func chooseManually(_ q: String) {
        let typed = query.trimmingCharacters(in: .whitespacesAndNewlines)
        setQueue(q, address: typed.isEmpty ? "Черга \(q)" : typed)
    }

    private func setQueue(_ q: String, address label: String) {
        let changed = q != queue
        AppSettings.queue = q
        AppSettings.address = label
        queue = q
        address = label
        if changed { schedule = nil }
        WidgetCenter.shared.reloadAllTimelines()
        Task { await refreshSchedule() }
    }

    func refreshSchedule() async {
        guard let q = queue else { return }
        loadingSchedule = true
        defer { loadingSchedule = false }
        do {
            let s = try await ScheduleRepository.fetchSchedule(queue: q)
            guard q == queue else { return }
            schedule = s
            scheduleError = nil
        } catch {
            guard q == queue else { return }
            scheduleError = "Не вдалося оновити графік: \(error.localizedDescription)"
        }
        await Notifier.reschedule(schedule)
        // Foreground reloads don't count against the widget's daily refresh budget.
        WidgetCenter.shared.reloadAllTimelines()
    }

    func setNotify(_ on: Bool) async {
        notifyMessage = nil
        if on, !(await Notifier.requestPermission()) {
            notifyMessage = "Дозвольте сповіщення для Світлографа в Параметрах."
            notify = false
            return
        }
        AppSettings.notify = on
        notify = on
        await Notifier.reschedule(schedule)
    }
}
