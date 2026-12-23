import SwiftUI
import UIKit

extension Color {
    /// Fixed sRGB colour from 0xRRGGBB.
    init(hex: UInt32, alpha: Double = 1) {
        self.init(.sRGB, red: Double(hex >> 16 & 0xFF) / 255, green: Double(hex >> 8 & 0xFF) / 255,
                  blue: Double(hex & 0xFF) / 255, opacity: alpha)
    }

    /// Follows light / dark mode at draw time (also inside widgets).
    init(light: UInt32, dark: UInt32) {
        func ui(_ h: UInt32) -> UIColor {
            UIColor(red: CGFloat(h >> 16 & 0xFF) / 255, green: CGFloat(h >> 8 & 0xFF) / 255, blue: CGFloat(h & 0xFF) / 255, alpha: 1)
        }
        self.init(uiColor: UIColor { $0.userInterfaceStyle == .dark ? ui(dark) : ui(light) })
    }
}

/// The current theme's colours (Themes.swift), read from the App Group on every access so the widget follows too.
enum Zap {
    static var theme: ZapTheme { AppSettings.theme }
    static var accent: Color { theme.color(\.primary) }
    static var on: Color { theme.color(\.bar) }
    static var maybe: Color { theme.color(\.maybe) }
    static var zMark: Color { theme.color(\.z) }
    static var background: Color { theme.color(\.surface) }
    /// List rows: white on light looks, the container colour on dark ones.
    static var card: Color { theme.color { $0.dark ? $0.container : 0xFFFFFF } }
    static var widgetCard: Color { theme.color(\.container) }
    static var text: Color { theme.color(\.on) }
    static var badge: Color { theme.color(\.pc) }
    static var badgeText: Color { theme.color(\.onPc) }
    static var chip: Color { theme.color(\.ec) }
    static var chipText: Color { theme.color(\.onEc) }

    static var wallpaper: LinearGradient {
        let t = theme
        return LinearGradient(colors: (0..<3).map { i in t.color { $0.wall[i] } },
                              startPoint: .topLeading, endPoint: .bottomTrailing)
    }
}

/// Colours of one widget style. Card follows dark mode; Затемнення / Без фону put white type on the wallpaper.
struct WidgetPalette {
    let background: Color?
    let text: Color
    let dim: Color
    let on: Color
    let maybe: Color
    let badge: Color
    let badgeText: Color
    let chip: Color
    let chipText: Color

    /// Outage segments: translucent fill with thin diagonal hatching.
    var track: Color { text.opacity(0.12) }
    var hatch: Color { text.opacity(0.32) }
    var outline: Color { text.opacity(0.3) }

    static func of(_ style: WidgetBackground) -> WidgetPalette {
        // White type on the wallpaper takes its accents from the theme's dark look.
        let night = Zap.theme.night
        return switch style {
        case .card:
            WidgetPalette(background: Zap.widgetCard, text: Zap.text, dim: Zap.text.opacity(0.68), on: Zap.on, maybe: Zap.maybe,
                          badge: Zap.badge, badgeText: Zap.badgeText, chip: Zap.chip, chipText: Zap.chipText)
        case .scrim, .none:
            WidgetPalette(background: style == .scrim ? Color(hex: 0x1E1714, alpha: 0.45) : nil,
                          text: .white, dim: .white.opacity(0.85), on: Color(hex: night.bar), maybe: Color(hex: night.bar, alpha: 0.45),
                          badge: Color(hex: night.primary), badgeText: Color(hex: night.onPrimary), chip: .white.opacity(0.22), chipText: .white)
        }
    }
}
