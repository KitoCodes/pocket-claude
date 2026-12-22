import SwiftUI

struct PanelActions {
    var setOn: @MainActor (Bool) -> Void = { _ in }
    var finishSetup: @MainActor () -> Void = {}
    var restoreSleep: @MainActor () -> Void = {}
    var chooseFolder: @MainActor () -> Void = {}
    var openSettings: @MainActor () -> Void = {}
    var quit: @MainActor () -> Void = {}
}

struct PanelView: View {
    var state: PanelState
    var actions = PanelActions()
    @Environment(\.accessibilityReduceMotion) private var reduceMotion

    var body: some View {
        VStack(spacing: 16) {
            LaptopView(mood: state.mood)
                .padding(.top, 14)

            VStack(spacing: 4) {
                Text(state.headline)
                    .font(.title2.weight(.semibold))
                Text(state.advice)
                    .foregroundStyle(.secondary)
                    .multilineTextAlignment(.center)
                    .fixedSize(horizontal: false, vertical: true)
            }
            .contentTransition(.opacity)
            .animation(.easeOut(duration: 0.15), value: [state.headline, state.advice])
            .accessibilityElement(children: .combine)

            if let notice = state.notice {
                Label(notice, systemImage: "info.circle.fill")
                    .fixedSize(horizontal: false, vertical: true)
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .padding(10)
                    .background(.orange.opacity(0.15), in: RoundedRectangle(cornerRadius: 10, style: .continuous))
                    .transition(.opacity.combined(with: .scale(scale: reduceMotion ? 1 : 0.97)).animation(.easeOut(duration: 0.2)))
            }

            FixButton(state: state, actions: actions)

            PhoneSwitch(state: state, setOn: actions.setOn)

            VStack(spacing: 8) {
                detail("folder", "Claude works in") {
                    Button(state.folderName, action: actions.chooseFolder)
                        .disabled(state.isOn || state.isBusy)
                        .help(state.isOn ? "Turn me off to pick another folder" : "Pick another folder")
                }
                if let battery = state.batteryText {
                    detail("battery.75percent", "Battery") { Text(battery).monospacedDigit() }
                }
            }

            HStack {
                Text("I turn off by myself at \(state.minimumBattery)% battery, or if I get too hot in your bag.")
                    .font(.caption)
                    .foregroundStyle(.secondary)
                    .fixedSize(horizontal: false, vertical: true)
                Spacer(minLength: 12)
                Button(action: actions.openSettings) { Image(systemName: "gearshape") }
                    .help("Settings")
                    .accessibilityLabel("Settings")
                Button("Quit", action: actions.quit)
            }
        }
        .padding(16)
        .frame(width: 320)
        .animation(reduceMotion ? nil : .spring(response: 0.35, dampingFraction: 1), value: state.mood)
        .animation(reduceMotion ? nil : .easeOut(duration: 0.2), value: state.notice)
    }

    private func detail(_ symbol: String, _ name: String, @ViewBuilder value: () -> some View) -> some View {
        HStack(spacing: 8) {
            Image(systemName: symbol).foregroundStyle(.secondary).frame(width: 20).accessibilityHidden(true)
            Text(name)
            Spacer()
            value()
        }
    }
}

/// The one switch. The panel and the welcome both show it.
struct PhoneSwitch: View {
    var state: PanelState
    var setOn: @MainActor (Bool) -> Void

    var body: some View {
        Toggle(isOn: Binding(get: { state.isOn }, set: { setOn($0) })) {
            Text("Use from my phone")
                .font(.body.weight(.medium))
                .frame(maxWidth: .infinity, alignment: .leading)
        }
        .toggleStyle(.switch)
        .controlSize(.large)
        .tint(LaptopView.colors(for: .ready)[1])
        .disabled(state.isBusy)
        .padding(.horizontal, 14)
        .padding(.vertical, 12)
        .background(.quaternary.opacity(0.6), in: RoundedRectangle(cornerRadius: 12, style: .continuous))
    }
}

/// The one button that fixes what is wrong, when something is.
struct FixButton: View {
    var state: PanelState
    var actions: PanelActions

    var body: some View {
        switch state.fix {
        case .finishSetup: BigButton("Help me set up", action: actions.finishSetup)
        case .restoreSleep: BigButton("Let my Mac sleep again", action: actions.restoreSleep)
        case nil: EmptyView()
        }
    }
}

struct BigButton: View {
    var title: String
    var action: @MainActor () -> Void

    init(_ title: String, action: @escaping @MainActor () -> Void) {
        self.title = title
        self.action = action
    }

    var body: some View {
        Button(action: action) { Text(title).frame(maxWidth: .infinity) }
            .buttonStyle(.borderedProminent)
            .controlSize(.large)
    }
}
