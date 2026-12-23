import SwiftUI

/// One look of a ZAP theme, the same hex values as the Android app (Themes.kt). Only the roles iOS uses.
struct Pal {
    let dark: Bool
    let primary, onPrimary, pc, onPc, surface, container, on, ec, onEc, bar, maybe, z: UInt32
    let wall: [UInt32]
}

private let warmPal = Pal(dark: false, primary: 0xEE9A62, onPrimary: 0x3A1A05, pc: 0xFFD9BE, onPc: 0x4A2208,
    surface: 0xFFF7F0, container: 0xFBEDE1, on: 0x3A2A20, ec: 0xF9D2D2, onEc: 0x4A1418,
    bar: 0xF4A06B, maybe: 0xF7CFA6, z: 0xF2B544, wall: [0xF9C9A6, 0xF3B7B0, 0xE7C9E4])
private let warmDarkPal = Pal(dark: true, primary: 0xFFB98C, onPrimary: 0x4A2208, pc: 0x6B3B1E, onPc: 0xFFE3D0,
    surface: 0x1E1714, container: 0x2A211C, on: 0xF3E6DC, ec: 0x6E2A2E, onEc: 0xFFD9DA,
    bar: 0xFFB98C, maybe: 0x8A5A3C, z: 0xFFD27A, wall: [0x5B3A2E, 0x3B2730, 0x211A22])
private let pinkPal = Pal(dark: false, primary: 0xE5679B, onPrimary: 0xFFFFFF, pc: 0xFFD6E5, onPc: 0x5A1030,
    surface: 0xFFF5F8, container: 0xFCEAF1, on: 0x3B1F2A, ec: 0xE9D3F5, onEc: 0x3D1458,
    bar: 0xF07AAE, maybe: 0xF8C3DA, z: 0xF06FA6, wall: [0xF9B7D0, 0xF3C6E6, 0xD9C9F5])
private let pinkDarkPal = Pal(dark: true, primary: 0xFFA6C9, onPrimary: 0x5A1030, pc: 0x6E2848, onPc: 0xFFD9E7,
    surface: 0x1F1418, container: 0x2B1C22, on: 0xF7E3EB, ec: 0x5B2A6E, onEc: 0xF0D7FF,
    bar: 0xFFA6C9, maybe: 0x7A4058, z: 0xFF8FBE, wall: [0x5A2440, 0x3A1E3A, 0x1E1424])
private let redBlackPal = Pal(dark: true, primary: 0xE5262E, onPrimary: 0xFFFFFF, pc: 0x3A0E10, onPc: 0xFFD9D9,
    surface: 0x0B0B0C, container: 0x161416, on: 0xF5F1F1, ec: 0x2A2A2C, onEc: 0xFF5A5F,
    bar: 0xE5262E, maybe: 0x6A1A1E, z: 0xFF2D36, wall: [0x5A0A0E, 0x0B0B0C, 0x0B0B0C])
private let blueYellowPal = Pal(dark: false, primary: 0x0057B7, onPrimary: 0xFFFFFF, pc: 0xFFD500, onPc: 0x2A2200,
    surface: 0xF5F8FF, container: 0xE8EEFB, on: 0x0E1F3D, ec: 0x0E2F66, onEc: 0xFFE873,
    bar: 0xFFC800, maybe: 0xFFE58A, z: 0xFFC300, wall: [0x5B9BEA, 0xFFE16B, 0xFFD43A])
private let blueYellowDarkPal = Pal(dark: true, primary: 0xFFD500, onPrimary: 0x1A1600, pc: 0x0057B7, onPc: 0xFFF3B0,
    surface: 0x0A1628, container: 0x11213A, on: 0xEAF1FF, ec: 0x3D3410, onEc: 0xFFE873,
    bar: 0xFFD500, maybe: 0x6B5E1F, z: 0xFFD500, wall: [0x0B2A55, 0x0A1628, 0x3D3410])
private let neonPal = Pal(dark: true, primary: 0x39FF6A, onPrimary: 0x001A08, pc: 0x0F3A1C, onPc: 0x7DFF9F,
    surface: 0x070A08, container: 0x0E1410, on: 0xD8FFE4, ec: 0x3A0A2A, onEc: 0xFF4FD8,
    bar: 0x39FF6A, maybe: 0x1C6B33, z: 0x39FF6A, wall: [0x0B1F12, 0x05080A, 0x2A0A26])
private let dustPal = Pal(dark: true, primary: 0xFF9E1F, onPrimary: 0x2A1500, pc: 0x5A3608, onPc: 0xFFD08A,
    surface: 0x1A1206, container: 0x261A0A, on: 0xFFE9C2, ec: 0x0F3B44, onEc: 0x7FE3F0,
    bar: 0xFFB347, maybe: 0x7A5222, z: 0xFFB020, wall: [0xE08A2A, 0xA8561A, 0x3A2008])
private let amoledPal = Pal(dark: true, primary: 0xFFFFFF, onPrimary: 0x000000, pc: 0x262626, onPc: 0xFFFFFF,
    surface: 0x000000, container: 0x0D0D0D, on: 0xFFFFFF, ec: 0x2A2A2A, onEc: 0xFFFFFF,
    bar: 0xFFFFFF, maybe: 0x5A5A5A, z: 0xFFFFFF, wall: [0x000000, 0x000000, 0x000000])
private let mintPal = Pal(dark: false, primary: 0x2FA57A, onPrimary: 0xFFFFFF, pc: 0xBFEBD8, onPc: 0x0A3324,
    surface: 0xF3FBF7, container: 0xE4F4EC, on: 0x10291F, ec: 0xFFD9CC, onEc: 0x4A1A0A,
    bar: 0x4CC594, maybe: 0xB5E6CF, z: 0x2FA57A, wall: [0xA8E6CC, 0xCDEFD9, 0xF3E9B5])

/// The theme picked in "Тема". Light themes switch to their night twin with dark mode; the moody ones are always dark.
enum ZapTheme: String, CaseIterable, Identifiable, Sendable {
    case warm, pink, redblack, bluey, neon, br2049, amoled, mint
    var id: String { rawValue }

    var label: String {
        switch self {
        case .warm: "Тепла пастель"
        case .pink: "Рожева"
        case .redblack: "Червоно-чорна"
        case .bluey: "Синьо-жовта"
        case .neon: "Неон 2077"
        case .br2049: "Пустка 2049"
        case .amoled: "Чорна AMOLED"
        case .mint: "Мʼята"
        }
    }

    var day: Pal {
        switch self {
        case .warm: warmPal
        case .pink: pinkPal
        case .redblack: redBlackPal
        case .bluey: blueYellowPal
        case .neon: neonPal
        case .br2049: dustPal
        case .amoled: amoledPal
        case .mint: mintPal
        }
    }

    var night: Pal {
        switch self {
        case .warm: warmDarkPal
        case .pink: pinkDarkPal
        case .bluey: blueYellowDarkPal
        default: day
        }
    }

    /// Forced appearance for the fixed looks; nil follows the system.
    var colorScheme: ColorScheme? {
        switch self {
        case .warm, .pink, .bluey: nil
        case .mint: .light
        default: .dark
        }
    }

    /// Alternate icon set in the asset catalog; nil is the primary (warm) AppIcon.
    var iconName: String? { self == .warm ? nil : "AppIcon-\(rawValue)" }

    /// A colour role that follows dark mode through the day / night pair.
    func color(_ role: (Pal) -> UInt32) -> Color { Color(light: role(day), dark: role(night)) }
}
