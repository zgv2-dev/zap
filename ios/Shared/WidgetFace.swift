import SwiftUI
import WidgetKit

/// Picks the face for a widget family; also used by the app's live preview.
struct WidgetFace: View {
    let family: WidgetFamily
    let schedule: Schedule
    let now: Date
    let palette: WidgetPalette

    var body: some View {
        switch family {
        case .systemSmall: SmallFace(schedule: schedule, now: now, palette: palette)
        case .accessoryRectangular: RectangularFace(schedule: schedule, now: now)
        case .accessoryCircular: CircularFace(schedule: schedule, now: now)
        case .accessoryInline: InlineFace(schedule: schedule, now: now)
        default: MediumFace(schedule: schedule, now: now, palette: palette)
        }
    }
}
