import SwiftUI

/// "Тема": round swatches, five per row, the picked one ringed in the accent colour.
struct ThemePicker: View {
    @Binding var selection: ZapTheme

    var body: some View {
        LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 4, alignment: .top), count: 5), spacing: 14) {
            ForEach(ZapTheme.allCases) { theme in
                Button { selection = theme } label: { swatch(theme) }
                    .buttonStyle(.plain)
                    .accessibilityLabel(theme.label)
                    .accessibilityAddTraits(theme == selection ? .isSelected : [])
            }
        }
        .padding(.vertical, 8)
    }

    private func swatch(_ theme: ZapTheme) -> some View {
        let p = theme.day
        return VStack(spacing: 6) {
            // Left half surface, top right the "power on" bar, bottom right the outage chip.
            HStack(spacing: 0) {
                Color(hex: p.surface)
                VStack(spacing: 0) { Color(hex: p.bar); Color(hex: p.ec) }
            }
            .frame(width: 46, height: 46)
            .clipShape(Circle())
            .overlay(Circle().stroke(.primary.opacity(0.15), lineWidth: 1))
            .padding(4)
            .overlay(Circle().stroke(theme == selection ? Zap.accent : .clear, lineWidth: 2.5))
            Text(theme.label)
                .font(.caption2)
                .multilineTextAlignment(.center)
                .lineLimit(2)
                .minimumScaleFactor(0.8)
                .foregroundStyle(theme == selection ? .primary : .secondary)
        }
    }
}
