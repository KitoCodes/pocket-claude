import SwiftUI

@main
struct PocketClaudeApp: App {
    @NSApplicationDelegateAdaptor private var delegate: AppDelegate

    var body: some Scene {
        MenuBarExtra {
            ControllerPanel(controller: delegate.controller, openSettings: delegate.showSettings)
        } label: {
            MenuBarIcon(controller: delegate.controller)
        }
        .menuBarExtraStyle(.window)
        .commands {
            CommandGroup(replacing: .appSettings) {
                Button("Settings…") { delegate.showSettings() }.keyboardShortcut(",")
            }
        }
    }
}

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, NSWindowDelegate {
    let controller = PocketController()
    private var window: NSWindow?
    private var settingsWindow: NSWindow?
    private var welcomeWindow: NSWindow?

    func applicationDidFinishLaunching(_ notification: Notification) {
        if let problem = FirstOpen.currentProblem() {
            FirstOpen.explain(problem)
            exit(0) // a second copy would fight over the same sleep setting
        }
        if FirstOpen.needsWelcome() { showWelcome() } else if controller.showsWindowAtStart { showWindow() }
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows: Bool) -> Bool {
        if let welcomeWindow { show(welcomeWindow) } else { showWindow() }
        return false
    }

    /// Quitting turns everything off, so closing the window must not quit.
    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { false }

    /// The same panel in a normal window, because the notch can hide menu bar icons.
    private func showWindow() {
        let window = window ?? PanelWindow(title: "Pocket Claude", content: ControllerPanel(controller: controller, openSettings: showSettings))
        self.window = window
        show(window)
    }

    func showSettings() {
        let window = settingsWindow ?? PanelWindow(title: "Pocket Claude Settings", content: ControllerSettings(controller: controller, showWelcome: showWelcome))
        settingsWindow = window
        show(window)
    }

    private func showWelcome() {
        let window = welcomeWindow ?? PanelWindow(title: "Welcome", content: ControllerWelcome(controller: controller) { [weak self] in
            self?.welcomeWindow?.close()
        })
        window.delegate = self
        welcomeWindow = window
        show(window)
    }

    /// Finishing, skipping and closing the welcome all end here.
    func windowWillClose(_ notification: Notification) {
        FirstOpen.welcomeSeen()
        // The window is still closing, so let that finish first.
        DispatchQueue.main.async {
            self.welcomeWindow = nil
            self.showWindow()
        }
    }

    private func show(_ window: NSWindow) {
        NSApp.activate()
        window.makeKeyAndOrderFront(nil)
    }

    /// `pocketclaude://off` is how Claude turns this off when asked from the phone.
    /// There is deliberately no "on": a web page must not be able to keep the Mac awake.
    func application(_ application: NSApplication, open urls: [URL]) {
        guard urls.contains(where: { $0.host() == "off" }) else { return }
        Task {
            try? await Task.sleep(for: .seconds(8)) // let Claude's reply reach the phone first
            controller.turnOff(reason: "Turned off from your phone.")
        }
    }

    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        Task {
            await controller.turnOffAndWait()
            sender.reply(toApplicationShouldTerminate: true)
        }
        return .terminateLater
    }
}

private struct MenuBarIcon: View {
    @ObservedObject var controller: PocketController

    var body: some View {
        Image(nsImage: MenuBarGlyph.image(MenuBarGlyph.look(for: controller.panelState.mood)))
            .accessibilityLabel("Pocket Claude: \(controller.panelState.headline)")
    }
}

private struct ControllerPanel: View {
    @ObservedObject var controller: PocketController
    var openSettings: @MainActor () -> Void

    var body: some View {
        PanelView(state: controller.panelState, actions: controller.panelActions(openSettings: openSettings))
            .onAppear(perform: controller.refresh)
            .modifier(ControllerLook(controller: controller))
    }
}

private struct ControllerWelcome: View {
    @ObservedObject var controller: PocketController
    var finish: @MainActor () -> Void

    var body: some View {
        WelcomeView(state: controller.panelState, claude: controller.claude, actions: controller.panelActions(),
                    signIn: controller.signIn, checkClaude: controller.checkClaude, finish: finish)
            .onAppear(perform: controller.refresh)
            .modifier(ControllerLook(controller: controller))
    }
}

private extension PocketController {
    func panelActions(openSettings: @escaping @MainActor () -> Void = {}) -> PanelActions {
        PanelActions(
            setOn: { $0 ? self.turnOn() : self.turnOff() },
            finishSetup: openSetup,
            restoreSleep: restoreNormalSleep,
            chooseFolder: chooseFolder,
            openSettings: openSettings,
            quit: { NSApp.terminate(nil) }
        )
    }
}

private struct ControllerSettings: View {
    @ObservedObject var controller: PocketController
    var showWelcome: @MainActor () -> Void

    var body: some View {
        SettingsView(theme: $controller.theme, appearance: $controller.appearance, minimumBattery: $controller.minimumBattery, turnsOffWhenIdle: $controller.turnsOffWhenIdle,
                     showsWindowAtStart: $controller.showsWindowAtStart,
                     folderName: controller.folderName, canChooseFolder: !controller.isOn && !controller.isBusy,
                     chooseFolder: controller.chooseFolder,
                     opensAtLogin: LoginItem.isOn, setOpensAtLogin: LoginItem.set, showWelcome: showWelcome)
            .modifier(ControllerLook(controller: controller))
    }
}

/// Your theme, for everything inside a window.
private struct ControllerLook: ViewModifier {
    @ObservedObject var controller: PocketController

    func body(content: Content) -> some View {
        content.environment(\.theme, controller.theme).background(WindowAppearance(appearance: controller.appearance))
    }
}
