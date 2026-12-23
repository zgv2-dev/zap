import SwiftUI
import WidgetKit

/// Separate rounded segments (small gaps, small inner corners, round ends). "On" is filled, outages are a
/// translucent track with diagonal hatching, unpublished hours an empty outline. `marker` (0…1) draws the
/// "now" line with a gap cut around it.
struct SegmentBar: View {
    let runs: [Run]
    var marker: Double?
    var height: CGFloat = 14
    var gap: CGFloat = 2
    let palette: WidgetPalette

    var body: some View {
        let stick: CGFloat = marker == nil ? 0 : 4
        GeometryReader { geo in
            let shapes = Segments(runs: runs, total: Runs.window, gap: gap, inset: stick)
            ZStack {
              ZStack {
                shapes.only([.off, .maybe]).fill(palette.track)
                shapes.only([.maybe]).fill(palette.maybe)
                Stripes().stroke(palette.hatch, lineWidth: 1.2).mask(shapes.only([.off]))
                shapes.only([nil]).stroke(palette.outline, lineWidth: 1)
                shapes.only([.on]).fill(palette.on).widgetAccentable()
              }
              .mask {
                  // Cut a gap around the "now" line.
                  ZStack {
                      Rectangle()
                      if let marker {
                          Rectangle().frame(width: 8).position(x: geo.size.width * marker, y: geo.size.height / 2)
                              .blendMode(.destinationOut)
                      }
                  }
                  .compositingGroup()
              }
                if let marker {
                    Capsule().fill(palette.text)
                        .frame(width: 3, height: geo.size.height)
                        .position(x: geo.size.width * marker, y: geo.size.height / 2)
                        .widgetAccentable()
                }
            }
        }
        .frame(height: height + 2 * stick)
        .accessibilityHidden(true)
    }
}

private struct Segments {
    let runs: [Run]
    let total: Int
    let gap: CGFloat
    let inset: CGFloat

    func only(_ powers: Set<Power?>) -> SegmentShape { SegmentShape(base: self, powers: powers) }

    func path(in rect: CGRect, powers: Set<Power?>) -> Path {
        let bar = rect.insetBy(dx: 0, dy: inset)
        let outer = bar.height / 2, inner = min(4, outer)
        let usable = bar.width - gap * CGFloat(max(0, runs.count - 1))
        var x = bar.minX
        var p = Path()
        for (i, r) in runs.enumerated() {
            let w = usable * CGFloat(r.to - r.from) / CGFloat(total)
            defer { x += w + gap }
            guard powers.contains(r.power), w > 0.5 else { continue }
            let radii = RectangleCornerRadii(topLeading: i == 0 ? outer : inner, bottomLeading: i == 0 ? outer : inner,
                                             bottomTrailing: i == runs.count - 1 ? outer : inner,
                                             topTrailing: i == runs.count - 1 ? outer : inner)
            p.addPath(UnevenRoundedRectangle(cornerRadii: radii, style: .continuous)
                .path(in: CGRect(x: x, y: bar.minY, width: w, height: bar.height)))
        }
        return p
    }
}

private struct SegmentShape: Shape {
    let base: Segments
    let powers: Set<Power?>
    func path(in rect: CGRect) -> Path { base.path(in: rect, powers: powers) }
}

private struct Stripes: Shape {
    func path(in rect: CGRect) -> Path {
        var p = Path()
        var x = rect.minX - rect.height
        while x < rect.maxX {
            p.move(to: CGPoint(x: x, y: rect.maxY))
            p.addLine(to: CGPoint(x: x + rect.height, y: rect.minY))
            x += 5
        }
        return p
    }
}
