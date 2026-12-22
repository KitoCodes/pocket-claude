import AppKit

/// Owns the on/off state: sleep, caffeinate and Remote Control always change together.
@MainActor
final class PocketController: ObservableObject {
    @Published private(set) var isOn = false
    @Published private(set) var isBusy = false
    @Published private(set) var remote: RemoteControl.State = .stopped
    @Published private(set) var sleepDisabled = Mac.sleepDisabled
    @Published private(set) var power = Mac.readPower()
    @Published private(set) var notice: String?
    /// nil until you pick one. Claude can change files in it, so it must be your choice.
    @Published private(set) var folder: URL?
    @Published var minimumBattery = Safety.minimumBattery(saved: UserDefaults.standard.integer(forKey: "minimumBattery")) {
        didSet {
            UserDefaults.standard.set(minimumBattery, forKey: "minimumBattery")
            checkPower()
        }
    }
    @Published var showsWindowAtStart = UserDefaults.standard.object(forKey: "showsWindowAtStart") as? Bool ?? true {
        didSet { UserDefaults.standard.set(showsWindowAtStart, forKey: "showsWindowAtStart") }
    }

    private static let folderKey = "folder"
    private let support: URL
    private var pidFile: URL { support.appendingPathComponent("remote.pid") }
    private lazy var remoteControl = RemoteControl(pidFile: pidFile) { [weak self] in self?.remote = $0 }
    private var guardProcess: Process?
    private var monitor: Timer?
    private var lastOperation: Task<Void, Never>?
    /// Turning off didn't bring normal sleep back, so keep trying. The lid may be closed with nobody looking.
    private var owesNormalSleep = false

    init() {
        let files = FileManager.default
        support = files.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
            .appendingPathComponent("Pocket Claude")
        try? files.createDirectory(at: support, withIntermediateDirectories: true)
        folder = UserDefaults.standard.string(forKey: Self.folderKey).map { URL(fileURLWithPath: $0) }
        monitor = Timer.scheduledTimer(withTimeInterval: 10, repeats: true) { [weak self] _ in
            MainActor.assumeIsolated { self?.checkPower() }
        }
    }

    var panelState: PanelState {
        PanelState(isOn: isOn, isBusy: isBusy, remote: remote, sleepDisabled: sleepDisabled,
                   batteryPercent: power.batteryPercent, onBattery: power.onBattery,
                   minimumBattery: minimumBattery, folderName: folderName, notice: notice)
    }

    var folderName: String { folder?.lastPathComponent ?? "Choose…" }

    // MARK: Actions

    func turnOn() {
        if folder == nil { chooseFolder() }
        guard folder != nil else { return }
        enqueue { await self.performOn() }
    }
    func turnOff(reason: String? = nil) { enqueue { await self.performOff(reason: reason) } }

    func turnOffAndWait() async {
        turnOff()
        await lastOperation?.value
    }

    /// For when sleep was left switched off by something else.
    func restoreNormalSleep() {
        enqueue {
            guard !self.isOn else { return }
            self.notice = await self.setSleepDisabled(false) ? nil : "Couldn't turn normal sleep back on."
        }
    }

    func chooseFolder() {
        let panel = NSOpenPanel()
        panel.canChooseDirectories = true
        panel.canChooseFiles = false
        panel.directoryURL = folder
        panel.prompt = "Use Folder"
        panel.message = "Choose the folder Claude works in when you use it from your phone."
        NSApp.activate()
        guard panel.runModal() == .OK, let url = panel.url else { return }
        folder = url
        UserDefaults.standard.set(url.path, forKey: Self.folderKey)
    }

    /// Opens Terminal at Claude's own questions. Those answers have to come from the user.
    func openSetup() {
        guard let folder else { return }
        let script = support.appendingPathComponent("Setup.command")
        let quotedFolder = "'" + folder.path.replacingOccurrences(of: "'", with: "'\\''") + "'"
        let text = """
        #!/bin/zsh -l
        export PATH="/opt/homebrew/bin:$HOME/.local/bin:/usr/local/bin:$PATH"
        cd \(quotedFolder) || exit 1
        claude auth status >/dev/null 2>&1 || claude auth login
        echo "Answer y to the questions below. When Claude says it is ready, press Ctrl+C and close this window."
        claude remote-control
        """
        do {
            try text.write(to: script, atomically: true, encoding: .utf8)
            try FileManager.default.setAttributes([.posixPermissions: 0o700], ofItemAtPath: script.path)
            NSWorkspace.shared.open(script)
        } catch {
            notice = "Couldn't open Terminal: \(error.localizedDescription)"
        }
    }

    // MARK: On and off

    /// Runs operations one at a time, so a low-battery stop can't overlap turning on.
    private func enqueue(_ operation: @escaping @MainActor () async -> Void) {
        let previous = lastOperation
        lastOperation = Task {
            await previous?.value
            isBusy = true
            await operation()
            refresh()
            isBusy = false
        }
    }

    private func performOn() async {
        guard !isOn else { return }
        refresh()
        guard let folder else { return }
        if let reason = Safety.reasonToStop(power, minimumBattery: minimumBattery) { notice = reason; return }
        guard FileManager.default.fileExists(atPath: folder.path) else {
            notice = "The folder \(folder.lastPathComponent) is missing. Choose another."
            return
        }
        guard await setSleepDisabled(true) else {
            notice = "Not turned on: macOS didn't allow it to stay awake."
            return
        }
        guard startGuard() else {
            owesNormalSleep = await !Mac.setSleepDisabled(false)
            notice = "Not turned on: caffeinate didn't start."
            return
        }
        owesNormalSleep = false
        notice = nil
        isOn = true
        remoteControl.start(in: folder)
    }

    private func performOff(reason: String?) async {
        guard isOn else { return }
        await remoteControl.stop()
        if await Mac.setSleepDisabled(false) {
            notice = reason
        } else {
            owesNormalSleep = true
            notice = "Turned off, but your Mac still won't sleep. Press the button below."
        }
        guardProcess?.terminate()
        guardProcess = nil
        isOn = false
        await sleepIfLidClosed()
    }

    /// The lid closed long ago, so macOS won't act on it again by itself.
    private func sleepIfLidClosed() async {
        if Mac.lidClosed, !Mac.sleepDisabled { _ = await Mac.run("/usr/bin/pmset", ["sleepnow"]) }
    }

    private func retryNormalSleep() async {
        guard owesNormalSleep, !isOn, await Mac.setSleepDisabled(false) else { return }
        owesNormalSleep = false
        notice = nil
        await sleepIfLidClosed()
    }

    private func setSleepDisabled(_ disabled: Bool) async -> Bool {
        if await Mac.setSleepDisabled(disabled) { return true }
        guard await Mac.installSleepRule() else { return false }
        return await Mac.setSleepDisabled(disabled)
    }

    /// Runs caffeinate, and undoes everything if this app crashes or is force-quit.
    private func startGuard() -> Bool {
        guard let script = Bundle.main.path(forResource: "guard", ofType: "sh") else { return false }
        let process = Process()
        process.executableURL = URL(fileURLWithPath: "/bin/sh")
        process.arguments = [script, "\(getpid())", pidFile.path,
                             "/usr/bin/sudo", "-n", "/usr/bin/pmset", "-a", "disablesleep", "0"]
        process.standardInput = FileHandle.nullDevice
        process.standardOutput = FileHandle.nullDevice
        process.standardError = FileHandle.nullDevice
        guard (try? process.run()) != nil else { return false }
        guardProcess = process
        return true
    }

    // MARK: Monitoring

    func refresh() {
        power = Mac.readPower()
        sleepDisabled = Mac.sleepDisabled
    }

    private func checkPower() {
        refresh()
        guard !isBusy else { return }
        if owesNormalSleep {
            if sleepDisabled { enqueue { await self.retryNormalSleep() } } else { owesNormalSleep = false }
        }
        guard isOn else { return }
        // Without the guard, a crash would leave the Mac awake for good.
        if guardProcess?.isRunning != true { _ = startGuard() }
        guard let reason = Safety.reasonToStop(power, minimumBattery: minimumBattery) else { return }
        turnOff(reason: "Turned off automatically. \(reason)")
    }
}
