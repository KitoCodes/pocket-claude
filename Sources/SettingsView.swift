import SwiftUI

struct SettingsView: View {
    @Binding var minimumBattery: Int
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
                Picker(selection: $minimumBattery) {
                    ForEach(Safety.batteryChoices, id: \.self) { Text("\($0)%").tag($0) }
                } label: {
                    Text("Turn off at low battery")
                    Text("So your Mac doesn't run empty in your bag.")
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
}
