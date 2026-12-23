import SwiftUI
import WidgetKit

enum PreviewKind: Int, CaseIterable, Identifiable {
    case small, medium, lock
    var id: Int { rawValue }
    var title: String {
        switch self {
        case .small: "Малий"
        case .medium: "Середній"
        case .lock: "Екран блокування"
        }
    }
}

/// The real widget views at real size on a wallpaper-like card, with a switch for which one to show.
struct PreviewCard: View {
    let schedule: Schedule
    let background: WidgetBackground
    @AppStorage("previewKind") private var kind = PreviewKind.medium.rawValue

    var body: some View {
        VStack(spacing: 14) {
            TimelineView(.periodic(from: .now, by: 60)) { ctx in
                ZStack {
                    RoundedRectangle(cornerRadius: 30, style: .continuous).fill(Zap.wallpaper)
                    preview(PreviewKind(rawValue: kind) ?? .medium, now: ctx.date)
                }
                .frame(height: 230)
            }
            Picker("Вигляд", selection: $kind) {
                ForEach(PreviewKind.allCases) { Text($0.title).tag($0.rawValue) }
            }
            .pickerStyle(.segmented)
        }
    }

    @ViewBuilder
    private func preview(_ kind: PreviewKind, now: Date) -> some View {
        let palette = WidgetPalette.of(background)
        switch kind {
        case .small: home(.systemSmall, width: 158, now: now, palette: palette)
        case .medium: home(.systemMedium, width: 338, now: now, palette: palette)
        case .lock: lock(now: now)
        }
    }

    private func home(_ family: WidgetFamily, width: CGFloat, now: Date, palette: WidgetPalette) -> some View {
        WidgetFace(family: family, schedule: schedule, now: now, palette: palette)
            .padding(16)
            .frame(width: width, height: 158)
            .background {
                RoundedRectangle(cornerRadius: 22, style: .continuous).fill(palette.background ?? .clear)
                    .shadow(color: .black.opacity(palette.background == nil ? 0 : 0.08), radius: 12, y: 4)
            }
    }

    private func lock(now: Date) -> some View {
        VStack(spacing: 6) {
            InlineFace(schedule: schedule, now: now).font(.system(size: 15, weight: .semibold))
            Text(Kyiv.hhmm(now))
                .font(.system(size: 60, weight: .semibold, design: .rounded))
                .lineLimit(1)
                .padding(.top, -6)
            HStack(spacing: 10) {
                CircularFace(schedule: schedule, now: now)
                    .frame(width: 64, height: 64)
                    .background(Circle().fill(.white.opacity(0.18)))
                RectangularFace(schedule: schedule, now: now)
                    .frame(width: 160, height: 64)
                    .padding(.horizontal, 8)
                    .background(RoundedRectangle(cornerRadius: 16, style: .continuous).fill(.white.opacity(0.18)))
            }
        }
        .foregroundStyle(.white)
        .environment(\.colorScheme, .dark)
        .environment(\.timeZone, Kyiv.timeZone)
    }
}
