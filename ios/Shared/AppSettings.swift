import Foundation

/// Widget backdrop, mirrors the Android styles.
enum WidgetBackground: String, CaseIterable, Identifiable, Sendable {
    case card, scrim, none
    var id: String { rawValue }
    var title: String {
        switch self {
        case .card: "Картка"
        case .scrim: "Затемнення"
        case .none: "Без фону"
        }
    }
}

/// The only things the app and the widget share, stored in the App Group: address, черга and settings.
/// The schedule itself is never stored; it is fetched fresh every time.
enum AppSettings {
    /// Comes from the `AppGroup` Info.plist key, which project.yml fills from the APP_GROUP build setting.
    static let groupID: String = (Bundle.main.object(forInfoDictionaryKey: "AppGroup") as? String) ?? "group.dev.zgv2.svitlograph"

    private static var defaults: UserDefaults { UserDefaults(suiteName: groupID) ?? .standard }

    static var queue: String? {
        get {
            guard let q = defaults.string(forKey: "queue"), !q.isEmpty else { return nil }
            return q
        }
        set { defaults.set(newValue, forKey: "queue") }
    }

    static var address: String {
        get { defaults.string(forKey: "address") ?? "" }
        set { defaults.set(newValue, forKey: "address") }
    }

    static var background: WidgetBackground {
        get { defaults.string(forKey: "background").flatMap(WidgetBackground.init) ?? .card }
        set { defaults.set(newValue.rawValue, forKey: "background") }
    }

    static var theme: ZapTheme {
        get { defaults.string(forKey: "theme").flatMap(ZapTheme.init) ?? .warm }
        set { defaults.set(newValue.rawValue, forKey: "theme") }
    }

    static var notify: Bool {
        get { defaults.bool(forKey: "notify") }
        set { defaults.set(newValue, forKey: "notify") }
    }
}
