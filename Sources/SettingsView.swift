import SwiftUI

struct SettingsView: View {
    @Binding var theme: Theme
    @Binding var appearance: Appearance
    @Binding var minimumBattery: Int
    @Binding var turnsOffWhenIdle: Bool
    @Binding var showsWindowAtStart: Bool
    var folderName: String
    var canChooseFolder = true
    var chooseFolder: @MainActor () -> Void = {}
    @State var opensAtLogin: Bool
    var setOpensAtLogin: @MainActor (Bool) -> String? = { _ in nil }
    var showWelcome: @MainActor () -> Void = {}
    @State private var loginProblem: String?

    var body: some View {
        Form {
            Section {
                LabeledContent("Theme") {
                    HStack(spacing: 8) { ForEach(Theme.allCases, id: \.self, content: swatch) }
                }
                Picker("Appearance", selection: $appearance) {
                    ForEach(Appearance.allCases, id: \.self) { Text($0.name).tag($0) }
                }
            }
            Section {
                Picker(selection: $minimumBattery) {
                    ForEach(Safety.batteryChoices, id: \.self) { Text("\($0)%").tag($0) }
                } label: {
                    Text("Turn off at low battery")
                    Text("So your Mac doesn't run empty in your bag.")
                }
                Toggle(isOn: $turnsOffWhenIdle) {
                    Text("Turn off after an hour without work")
                    Text("Saves battery when no Claude agent is working. You can only turn it on again at your Mac.")
                }
                LabeledContent {
                    Button(folderName, action: chooseFolder).disabled(!canChooseFolder)
                } label: {
                    Text("Claude works in")
                    Text(canChooseFolder ? "The folder Claude opens when you use it from your phone." : "Turn the switch off to pick another folder.")
                }
            }
            Section {
                Toggle(isOn: Binding(get: { opensAtLogin }, set: { on in
                    loginProblem = setOpensAtLogin(on)
                    opensAtLogin = loginProblem == nil && on
                })) {
                    Text("Open when I log in")
                    Text(loginProblem ?? "The switch stays off until you flip it.")
                        .foregroundStyle(loginProblem == nil ? AnyShapeStyle(.secondary) : AnyShapeStyle(.orange))
                }
                Toggle(isOn: $showsWindowAtStart) {
                    Text("Show the window when it opens")
                    Text("When this is off, click the laptop in the menu bar.")
                }
            }
            Section {
                LabeledContent {
                    Button("Show", action: showWelcome)
                } label: {
                    Text("Welcome")
                    Text("The setup steps from the first time you opened Pocket Claude.")
                }
            }
        }
        .formStyle(.grouped)
        .toggleStyle(.switch)
        .frame(width: 420)
        .fixedSize(horizontal: false, vertical: true)
    }

    private func swatch(_ choice: Theme) -> some View {
        Button { theme = choice } label: {
            Circle()
                .fill(LinearGradient(colors: choice.ready, startPoint: .top, endPoint: .bottom))
                .frame(width: 20, height: 20)
                .padding(3)
                .overlay(Circle().strokeBorder(.primary, lineWidth: theme == choice ? 2 : 0))
                .contentShape(Circle())
        }
        .buttonStyle(.plain)
        .help(choice.name)
        .accessibilityLabel(choice.name)
        .accessibilityAddTraits(theme == choice ? .isSelected : [])
    }
}
