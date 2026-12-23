import SwiftUI

/// The lightning "Z" of the ZAP wordmark (100×120 path, same as the Android launcher icon).
struct ZBolt: Shape {
    func path(in rect: CGRect) -> Path {
        let pts: [(CGFloat, CGFloat)] = [(6, 2), (96, 2), (96, 18), (58, 52), (84, 52), (32, 100), (94, 100),
                                         (94, 118), (4, 118), (4, 102), (42, 68), (16, 68), (70, 20), (6, 20)]
        let s = min(rect.width / 100, rect.height / 120)
        let dx = rect.minX + (rect.width - 100 * s) / 2, dy = rect.minY + (rect.height - 120 * s) / 2
        var p = Path()
        p.addLines(pts.map { CGPoint(x: dx + $0.0 * s, y: dy + $0.1 * s) })
        p.closeSubpath()
        return p
    }
}

/// "ZAP": the bolt Z, then "AP" in black weight, bottoms aligned.
struct Wordmark: View {
    var height: CGFloat = 30

    var body: some View {
        HStack(alignment: .lastTextBaseline, spacing: height * 0.04) {
            ZBolt().fill(Zap.zMark)
                .frame(width: height * 100 / 120, height: height)
                .alignmentGuide(.lastTextBaseline) { $0[.bottom] }
            Text("AP")
                .font(.system(size: height * 1.3, weight: .black, design: .default).width(.expanded))
                .kerning(-0.5)
                .foregroundStyle(Zap.text)
        }
        .accessibilityElement()
        .accessibilityLabel("ZAP")
    }
}
