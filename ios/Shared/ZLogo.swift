import SwiftUI
import UIKit

/// The app's name as the wordmark shows it (DEV may still pick "світлограф").
let wordmarkText = "Світлограф"

/// The soft bolt of the app icon (100×120 path, same as the Android wordmark), filled and stroked
/// (12 units, round join) in a 112×132 box because the stroke overflows the path by 6 units.
struct ZBolt: Shape {
    func path(in rect: CGRect) -> Path {
        let pts: [(CGFloat, CGFloat)] = [(64, 2), (12, 70), (46, 70), (34, 118), (88, 46), (54, 46)]
        let s = min(rect.width / 112, rect.height / 132)
        let dx = rect.minX + (rect.width - 112 * s) / 2 + 6 * s, dy = rect.minY + (rect.height - 132 * s) / 2 + 6 * s
        var p = Path()
        p.addLines(pts.map { CGPoint(x: dx + $0.0 * s, y: dy + $0.1 * s) })
        p.closeSubpath()
        return p.union(p.strokedPath(StrokeStyle(lineWidth: 12 * s, lineJoin: .round)))
    }
}

/// The soft bolt (≈1.1× the cap height, centred on the caps), an 8-unit gap, then [wordmarkText].
/// Steps the font down when the header is too narrow for the full size.
struct Wordmark: View {
    var size: CGFloat = 30

    var body: some View {
        ViewThatFits(in: .horizontal) {
            ForEach([size, size * 0.9, size * 0.8, size * 0.7], id: \.self) { mark($0) }
        }
        .accessibilityElement()
        .accessibilityLabel(wordmarkText)
    }

    private func mark(_ size: CGFloat) -> some View {
        let cap = UIFont.systemFont(ofSize: size, weight: .black).capHeight
        let bolt = cap * 1.1
        return HStack(alignment: .firstTextBaseline, spacing: bolt * 8 / 132) {
            ZBolt().fill(Zap.zMark)
                .frame(width: bolt * 112 / 132, height: bolt)
                .alignmentGuide(.firstTextBaseline) { $0[.bottom] - (bolt - cap) / 2 }
            Text(wordmarkText)
                .font(.system(size: size, weight: .black).width(.expanded))
                .kerning(-0.5)
                .foregroundStyle(Zap.text)
                .lineLimit(1)
                .fixedSize()
        }
    }
}
