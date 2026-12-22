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
final class AppDelegate: NSObject, NSApplicationDelegate {
    let controller = PocketController()
    private var window: NSWindow?
    private var settingsWindow: NSWindow?

    func applicationDidFinishLaunching(_ notification: Notification) {
        // A second copy would fight over the same sleep setting.
        let copies = NSRunningApplication.runningApplications(withBundleIdentifier: Bundle.main.bundleIdentifier ?? "")
        if copies.count > 1 { exit(0) }
        if controller.showsWindowAtStart { showWindow() }
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows: Bool) -> Bool {
        showWindow()
        return false
    }

    /// Quitting turns everything off, so closing the window must not quit.
    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { false }

    /// The same panel in a normal window, because the notch can hide menu bar icons.
    private func showWindow() {
        let window = window ?? makeWindow("Pocket Claude", ControllerPanel(controller: controller, openSettings: showSettings))
        self.window = window
        show(window)
    }

    func showSettings() {
        let window = settingsWindow ?? makeWindow("Pocket Claude Settings", ControllerSettings(controller: controller))
        settingsWindow = window
        show(window)
    }

    private func show(_ window: NSWindow) {
        NSApp.activate()
        window.makeKeyAndOrderFront(nil)
    }

    private func makeWindow(_ title: String, _ content: some View) -> NSWindow {
        let panel = NSHostingController(rootView: content)
        let window = NSWindow(contentViewController: panel)
        window.title = title
        window.styleMask = [.titled, .closable]
        window.isReleasedWhenClosed = false
        window.setContentSize(panel.view.fittingSize) // it needs its real size to be centred
        window.center()
        return window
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
        PanelView(state: controller.panelState, actions: PanelActions(
            setOn: { $0 ? controller.turnOn() : controller.turnOff() },
            finishSetup: controller.openSetup,
            restoreSleep: controller.restoreNormalSleep,
            chooseFolder: controller.chooseFolder,
            openSettings: openSettings,
            quit: { NSApp.terminate(nil) }
        ))
        .onAppear(perform: controller.refresh)
    }
}

private struct ControllerSettings: View {
    @ObservedObject var controller: PocketController

    var body: some View {
        SettingsView(minimumBattery: $controller.minimumBattery, showsWindowAtStart: $controller.showsWindowAtStart,
                     folderName: controller.folderName, canChooseFolder: !controller.isOn && !controller.isBusy,
                     chooseFolder: controller.chooseFolder,
                     opensAtLogin: LoginItem.isOn, setOpensAtLogin: LoginItem.set)
    }
}
