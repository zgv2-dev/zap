import SwiftUI

/// Wordmark, refresh and "…" glass buttons, then the chosen address and черга.
struct HeaderView: View {
    @ObservedObject var model: AppModel
    let openAddress: () -> Void

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            HStack(alignment: .center) {
                Wordmark(height: 30)
                Spacer()
                GlassCircleButton { Task { await model.refreshSchedule() } } label: {
                    Image(systemName: "arrow.clockwise")
                        .font(.system(size: 17, weight: .semibold))
                        .opacity(model.loadingSchedule ? 0.4 : 1)
                }
                .accessibilityLabel("Оновити")
                Menu {
                    Button("Змінити адресу", systemImage: "mappin.and.ellipse", action: openAddress)
                    Link(destination: URL(string: "https://www.zoe.com.ua/outage/")!) {
                        Label("Графіки на zoe.com.ua", systemImage: "safari")
                    }
                } label: {
                    Image(systemName: "ellipsis").font(.system(size: 17, weight: .semibold))
                        .frame(width: 44, height: 44)
                        .glassSurface(in: Circle())
                }
                .accessibilityLabel("Ще")
            }
            .foregroundStyle(Zap.text)
            Label {
                Text(addressLine).lineLimit(2)
            } icon: {
                Image(systemName: "mappin.circle.fill").foregroundStyle(Zap.accent)
            }
            .font(.subheadline.weight(.medium))
            .foregroundStyle(.secondary)
        }
    }

    private var addressLine: String {
        guard let q = model.queue else { return "Адресу не вибрано" }
        let a = model.address.isEmpty || model.address == "Черга \(q)" ? nil : model.address
        return [a, "черга \(q)"].compactMap { $0 }.joined(separator: " · ")
    }
}
