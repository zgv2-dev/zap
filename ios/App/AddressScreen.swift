import SwiftUI

/// Street then house autocomplete over zoe.com.ua's address table, or a manual черга.
struct AddressScreen: View {
    @ObservedObject var model: AppModel
    @Environment(\.dismiss) private var dismiss

    var body: some View {
        List {
            Section {
                if model.loadingAddresses {
                    HStack(spacing: 8) {
                        ProgressView()
                        Text("Завантаження списку адрес…").foregroundStyle(.secondary)
                    }
                }
                if let msg = model.addressMessage {
                    Text(msg).foregroundStyle(.red).font(.callout)
                }
                ForEach(model.matches) { m in
                    Button { model.choose(m); dismiss() } label: {
                        VStack(alignment: .leading, spacing: 2) {
                            Text(m.label).foregroundStyle(m.notSwitchedOff ? Color.secondary : Color.primary)
                            Text(m.notSwitchedOff ? "Не вимикається за графіком погодинних відключень" : "Черга \(m.queue)")
                                .font(.caption)
                                .foregroundStyle(.secondary)
                        }
                    }
                    .disabled(m.notSwitchedOff)
                }
            } footer: {
                if model.matches.isEmpty { Text("Введіть вулицю, потім номер будинку, напр. «Патріотична 58А».") }
            }
            Section("Або оберіть чергу вручну") {
                LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 8), count: 4), spacing: 8) {
                    ForEach(allQueues, id: \.self) { q in
                        let selected = model.queue == q
                        Button { model.chooseManually(q); dismiss() } label: {
                            Text(q)
                                .font(.body.weight(.semibold).monospacedDigit())
                                .frame(maxWidth: .infinity, minHeight: 40)
                                .background(RoundedRectangle(cornerRadius: 12, style: .continuous)
                                    .fill(selected ? Zap.accent : Color.secondary.opacity(0.12)))
                                .foregroundStyle(selected ? Color.white : Color.primary)
                        }
                        // Borderless: otherwise a tap anywhere in the row fires every button in it.
                        .buttonStyle(.borderless)
                    }
                }
                .padding(.vertical, 4)
            }
        }
        .navigationTitle("Адреса")
        .navigationBarTitleDisplayMode(.inline)
        .searchable(text: $model.query, placement: .navigationBarDrawer(displayMode: .always), prompt: "Вулиця, будинок")
        .autocorrectionDisabled()
        .textInputAutocapitalization(.never)
        .onSubmit(of: .search) { model.submitSearch() }
        .task { await model.loadAddresses() }
    }
}
