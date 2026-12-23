import SwiftUI

struct ContentView: View {
    @StateObject private var model = AppModel()
    @Environment(\.scenePhase) private var scenePhase
    @State private var path: [String] = []

    var body: some View {
        NavigationStack(path: $path) {
            List {
                // Rows get a new identity on a theme change so they redraw with the new colours
                // (they read them from settings); the List itself stays, so the scroll position holds.
                Group {
                Section {
                    HeaderView(model: model) { path = ["address"] }
                        .listRowBackground(Color.clear)
                        .listRowInsets(EdgeInsets(top: 8, leading: 4, bottom: 4, trailing: 4))
                }
                Section {
                    PreviewCard(schedule: model.schedule ?? .sample(), background: model.background)
                        .listRowBackground(Color.clear)
                        .listRowInsets(EdgeInsets())
                }
                Section { addWidgetHint }.listRowBackground(Zap.card)
                if model.queue != nil { scheduleSection }
                settingsSection
                Section {
                    ThemePicker(selection: $model.theme)
                } header: {
                    Text("Тема")
                }
                .listRowBackground(Zap.card)
                Section {} footer: { footer }
                }
                .id(model.theme)
            }
            .listStyle(.insetGrouped)
            .listSectionSpacing(18)
            .scrollContentBackground(.hidden)
            .background(Zap.background.ignoresSafeArea())
            .toolbar(.hidden, for: .navigationBar)
            .refreshable { await model.refreshSchedule() }
            .navigationDestination(for: String.self) { _ in AddressScreen(model: model) }
        }
        .tint(Zap.accent)
        .foregroundStyle(Zap.text, Zap.text.opacity(0.62), Zap.text.opacity(0.38))
        .preferredColorScheme(model.theme.colorScheme)
        .task {
            if model.queue == nil { path = ["address"] }
            await model.start()
        }
        .onChange(of: scenePhase) {
            if scenePhase == .active { Task { await model.refreshSchedule() } }
        }
    }

    private var addWidgetHint: some View {
        HStack(spacing: 14) {
            Image(systemName: "plus")
                .font(.system(size: 22, weight: .semibold))
                .foregroundStyle(Zap.accent)
                .frame(width: 48, height: 48)
                .background(RoundedRectangle(cornerRadius: 12, style: .continuous).fill(Zap.accent.opacity(0.14)))
            Text("Утримуйте палець на головному екрані, торкніться **Редагувати → Додати віджет** і знайдіть **ZAP**")
                .font(.subheadline)
        }
        .padding(.vertical, 4)
    }

    private var scheduleSection: some View {
        Section {
            TimelineView(.periodic(from: .now, by: 60)) { ctx in
                let now = ctx.date
                let tomorrow = Kyiv.addDays(1, to: Kyiv.startOfDay(now))
                if let s = model.schedule {
                    DayRow(title: "Сьогодні", date: now, day: s.today(now), nowMinute: Kyiv.minuteOfDay(now))
                    DayRow(title: "Завтра", date: tomorrow, day: s.tomorrow(now))
                } else if model.loadingSchedule {
                    HStack(spacing: 8) { ProgressView(); Text("Завантаження графіка…").foregroundStyle(.secondary) }
                }
            }
            if let err = model.scheduleError {
                Text(err).foregroundStyle(.red).font(.callout)
            }
        } header: {
            Text("Графік")
        }
        .listRowBackground(Zap.card)
    }

    private var settingsSection: some View {
        Section {
            Picker("Фон", selection: $model.background) {
                ForEach(WidgetBackground.allCases) { Text($0.title).tag($0) }
            }
            .pickerStyle(.menu)
            Toggle("Сповіщати перед вимкненням", isOn: Binding(
                get: { model.notify },
                set: { on in Task { await model.setNotify(on) } }))
            if let msg = model.notifyMessage {
                Text(msg).font(.footnote).foregroundStyle(.secondary)
            }
            NavigationLink(value: "address") {
                LabeledContent("Адреса", value: model.queue.map { "черга \($0)" } ?? "не вибрано")
            }
        } header: {
            Text("Віджет")
        }
        .listRowBackground(Zap.card)
    }

    private var footer: some View {
        let time = model.schedule.map { "оновлено о \(Kyiv.hhmm($0.fetchedAt))" } ?? "ще не оновлено"
        return Text("Дані з zoe.com.ua та svitlo.zp.ua, \(time). Графік може змінитися протягом дня.")
            .frame(maxWidth: .infinity, alignment: .center)
            .multilineTextAlignment(.center)
    }
}

#Preview {
    ContentView()
}
